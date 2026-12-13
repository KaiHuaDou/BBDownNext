using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

using BBDown.Core.Download;
using BBDown.Core.Entity;
using BBDown.Core.Util;

using static BBDown.Core.Download.DownloadUtil;
using static BBDown.Core.Logger;
using static BBDown.Core.Util.RetryUtil;

namespace BBDown.Core.Media;

public static class PageAssets
{
    // 混流封面（C）落共享封面文件供 MuxFinish 嵌进视频；非必要项，独立重试，耗尽仅跳过
    internal static async Task PrepareMuxCoverAsync(DownloadSession session, CancellationToken ct = default)
    {
        var (myOption, ctx, pageCtx, _, _, _) = session;
        if (File.Exists(pageCtx.CoverPath))
        {
            return;
        }

        try
        {
            await RetryAsync(
                async ( ) => await DownloadFileAsync(pageCtx.CoverUrl, pageCtx.CoverPath, new DownloadConfig { Cookie = ctx.Fetch.Cfg.Cookie, Aria2cPath = ctx.Run.Tools.Aria2c }, ct),
                myOption.MaxRetry, "封面", ct, ex => PageDownload.ShouldRetry(ex, ct));
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception ex)
        {
            LogWarn($"封面下载失败，已跳过：{ex.Message}");
        }
    }

    // 字幕清单（player 已取到的清单优先）→ 并行下载 → 移到输出目录；各语言互不依赖
    // 只交回成功写入的字幕，供混流内嵌与收尾逻辑使用
    internal static async Task<List<Subtitle>> PrepareSubtitlesAsync(DownloadSession session, CancellationToken ct = default)
    {
        var (myOption, ctx, pageCtx, _, _, _) = session;
        var p = pageCtx.Page;
        // SubUtil 不建目录，字幕先落分 P 临时目录再移出
        Directory.CreateDirectory(pageCtx.TempDir);

        LogDebug("获取字幕...");
        var subtitleInfo = await SubUtil.GetSubtitlesAsync(p.Aid, p.Cid, p.EpId, p.Index, myOption.Api == ApiType.Intl, ctx.Fetch.Cfg, session.PlayerSubtitles, ct);
        if (!myOption.Content.Has(DownloadContent.AiSubtitle) && subtitleInfo.Count != 0)
        {
            Log("跳过下载 AI 字幕");
            subtitleInfo = [.. subtitleInfo.Where(s => !s.Lan.StartsWith("ai-"))];
        }

        // 各语言字幕互相独立：每份字幕独立重试，耗尽仅跳过该语言
        var options = new ParallelOptions { MaxDegreeOfParallelism = 4, CancellationToken = ct };
        await Parallel.ForEachAsync(subtitleInfo, options, async (s, token) =>
        {
            s.Path = Path.Combine(pageCtx.TempDir, Path.GetFileName(s.Path));
            Log($"下载字幕 {s.Lan} => {SubUtil.GetSubtitleCode(s.Lan).Name}...");
            LogDebug("下载：{0}", s.Url);
            try
            {
                await RetryAsync(
                    async ( ) => await SubUtil.SaveSubtitleAsync(s.Url, s.Path, ctx.Fetch.Cfg, token),
                    myOption.MaxRetry, $"字幕 {s.Lan}", token, ex => PageDownload.ShouldRetry(ex, token));
            }
            catch (OperationCanceledException)
            {
                throw;
            }
            catch (Exception ex)
            {
                LogWarn($"字幕 {s.Lan} 下载失败，已跳过：{ex.Message}");
                s.Path = "";
                return;
            }

            if (File.Exists(s.Path) && File.ReadAllText(s.Path).Length != 0)
            {
                MoveSubtitleToOutput(s, ctx, pageCtx);
            }
            else
            {
                if (File.Exists(s.Path))
                {
                    File.Delete(s.Path);
                }

                s.Path = "";
            }
        });

        return [.. subtitleInfo.Where(s => !string.IsNullOrEmpty(s.Path))];
    }

    // 弹幕与独立封面：两者互不依赖，失败只告警跳过该项
    internal static async Task WriteAsync(DownloadSession session, string savePath, PagePlan plan, CancellationToken ct = default)
    {
        if (plan.Danmaku)
        {
            try
            {
                await RetryAsync(
                    async ( ) => await DownloadDanmakuAsync(session, savePath, ct),
                    session.Options.MaxRetry, "弹幕", ct, ex => PageDownload.ShouldRetry(ex, ct));
            }
            catch (OperationCanceledException)
            {
                throw;
            }
            catch (Exception ex)
            {
                LogWarn($"弹幕下载失败，已跳过：{ex.Message}");
            }
        }

        if (plan.Cover)
        {
            await DownloadCoverAsync(session, savePath, ct);
        }
    }

    // 独立封面（c）落输出目录；非必要项，独立重试，耗尽仅跳过
    private static async Task DownloadCoverAsync(DownloadSession session, string savePath, CancellationToken ct)
    {
        var (_, _, pageCtx, _, downloadConfig, sink) = session;
        var coverPath = Path.ChangeExtension(savePath, Path.GetExtension(pageCtx.CoverUrl));
        try
        {
            await RetryAsync(
                async ( ) => await DownloadFileAsync(pageCtx.CoverUrl, coverPath, downloadConfig, ct),
                session.Options.MaxRetry, "封面", ct, ex => PageDownload.ShouldRetry(ex, ct));
            // 封面 URL 为空时 DownloadFileAsync 直接返回不写文件，不应当作已保存回报
            if (!string.IsNullOrEmpty(pageCtx.CoverUrl))
            {
                sink.Saved?.Invoke(coverPath);
            }
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception ex)
        {
            LogWarn($"封面下载失败，已跳过：{ex.Message}");
        }
    }

    // 字幕用页级模板命名：与所选画质无关，各语言靠语言段区分
    private static void MoveSubtitleToOutput(Subtitle s, WorkContext ctx, PageContext pageCtx)
    {
        var outSubPath = SavePath.Build(ctx, pageCtx, null, null);
        var outDir = Path.GetDirectoryName(outSubPath);
        if (!string.IsNullOrEmpty(outDir))
        {
            Directory.CreateDirectory(outDir);
        }

        // 扩展名沿用源文件：INTL 非 json 接口下发的是 ASS 成品，统一替换为 .srt 会让播放器无法渲染
        // 语言段已在 SubUtil 产生时净化，此处无需重复处理
        outSubPath = Path.ChangeExtension(outSubPath, $".{s.Lan}{Path.GetExtension(s.Path)}");
        File.Move(s.Path, outSubPath, true);
        // 移动后临时路径失效，回写输出路径供混流内嵌与收尾逻辑使用
        s.Path = outSubPath;
    }

    // 弹幕端点 comment.bilibili.com 无论是否携带 Accept-Encoding 都强制返回 deflate 压缩内容
    //（bilibili-API-collect/docs/danmaku/danmaku_xml.md），必须经带自动解压的 AppHttpClient 获取
    // 通用下载器为媒体流关闭了自动解压，aria2c 亦无解压能力，二者写入的都是压缩原始字节
    // 空响应表示该视频没有弹幕，不写文件
    private static async Task DownloadDanmakuAsync(DownloadSession session, string savePath, CancellationToken ct)
    {
        var (_, ctx, pageCtx, _, _, _) = session;
        var p = pageCtx.Page;
        var danmakuXmlPath = Path.ChangeExtension(savePath, ".xml");
        var danmakuAssPath = Path.ChangeExtension(savePath, ".ass");

        if (!File.Exists(danmakuXmlPath))
        {
            Log("正在下载 XML 弹幕文件...");
            var xml = await HTTPUtil.GetWebSourceAsync($"{BiliApi.DanmakuXml}/{p.Cid}.xml", ctx.Fetch.Cfg, null, ct);
            if (xml.Length != 0)
            {
                var destDir = Path.GetDirectoryName(danmakuXmlPath);
                if (!string.IsNullOrEmpty(destDir))
                {
                    Directory.CreateDirectory(destDir);
                }

                await File.WriteAllTextAsync(danmakuXmlPath, xml, Encoding.UTF8, ct);
            }
        }

        var danmakus = File.Exists(danmakuXmlPath) ? DanmakuUtil.ParseXml(danmakuXmlPath) : null;
        if (danmakus == null)
        {
            if (File.Exists(danmakuXmlPath))
            {
                Log("XML 弹幕解析失败");
                File.Delete(danmakuXmlPath);
            }
            else
            {
                Log("当前视频没有弹幕");
            }
        }
        else if (danmakus.Length == 0)
        {
            Log("当前视频没有弹幕");
            File.Delete(danmakuXmlPath);
        }
        else if (ctx.Run.DownloadDanmakuFormats.Contains(DanmakuFormat.Ass))
        {
            Log("正在保存 ASS 弹幕文件...");
            await DanmakuUtil.SaveAsAssAsync(danmakus, danmakuAssPath, ct);
        }

        if (!ctx.Run.DownloadDanmakuFormats.Contains(DanmakuFormat.Xml) && File.Exists(danmakuXmlPath))
        {
            File.Delete(danmakuXmlPath);
        }
    }
}
