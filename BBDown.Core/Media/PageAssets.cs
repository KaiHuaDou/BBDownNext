using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

using BBDown.Core.Download;
using BBDown.Core.Entity;
using BBDown.Core.Mux;
using BBDown.Core.Util;

using static BBDown.Core.Download.DownloadUtil;
using static BBDown.Core.Logger;
using static BBDown.Core.Util.RetryUtil;

namespace BBDown.Core.Media;

public static class PageAssets
{
    // DASH 与 FLV 共用的弹幕产出收口：独立重试，耗尽仅告警跳过（不影响音视频）
    // 返回非 null 表示纯弹幕任务已写入完成（无音视频可下，Abort），null 表示继续走音视频流程
    internal static async Task<PageOutcome?> TryDownloadDanmakuAsync(DownloadSession session, string savePath, TrackSelection selection, CancellationToken ct)
    {
        if (!session.Options.Content.Has(DownloadContent.Danmaku))
        {
            return null;
        }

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

        // 仅在无音视频、且封面交由后续封面步骤处理时在此中止：
        // 封面步骤在本方法之后执行，无条件中止会静默丢掉封面（-get cd）
        return session.Options.Content.IsAssetOnlyAfterCover( ) ? PageOutcome.Abort(selection) : null;
    }

    // DASH 与 FLV 共用的独立封面（c）产出收口：独立重试，耗尽仅告警跳过（不影响音视频）
    // 返回非 null 表示纯封面任务已写入完成（无音视频可下，Abort），null 表示继续走音视频流程
    internal static async Task<PageOutcome?> TryDownloadCoverAsync(DownloadSession session, string savePath, TrackSelection selection, CancellationToken ct)
    {
        if (!session.Options.Content.Has(DownloadContent.Cover))
        {
            return null;
        }

        var (_, _, pageCtx, _, downloadConfig, sink) = session;
        var coverPath = Path.ChangeExtension(savePath, Path.GetExtension(pageCtx.CoverUrl));
        try
        {
            await RetryAsync(
                async ( ) => await DownloadFileAsync(pageCtx.CoverUrl, coverPath, downloadConfig, ct),
                session.Options.MaxRetry, "封面", ct, ex => PageDownload.ShouldRetry(ex, ct));
            MuxFinish.TryDeleteEmptyDir(pageCtx.TempDir);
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

        return session.Options.Content.IsAssetOnly( ) ? PageOutcome.Abort(selection) : null;
    }

    internal static async Task<List<Subtitle>> PrepareAsync(DownloadSession session, CancellationToken ct = default)
    {
        var (myOption, ctx, pageCtx, _, _, _) = session;
        var p = pageCtx.Page;
        Directory.CreateDirectory(pageCtx.TempDir);

        // 混流封面（C）需要临时封面文件；独立封面（c）不走临时目录，由 DashDownload 直接落到输出路径
        // 封面非必要项，独立重试，耗尽仅跳过（不影响音视频）
        if (myOption.Content.Has(DownloadContent.MuxCover) && !File.Exists(pageCtx.CoverPath))
        {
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

        // 无 s / S 则不下字幕；S 不依赖 s（AI 字幕与普通字幕独立）
        if (!myOption.Content.HasAny(DownloadContent.Subtitle | DownloadContent.AiSubtitle))
        {
            return [];
        }

        LogDebug("获取字幕...");
        var subtitleInfo = await SubUtil.GetSubtitlesAsync(p.Aid, p.Cid, p.EpId, p.Index, myOption.Api == ApiType.Intl, ctx.Fetch.Cfg, session.PlayerSubtitles, ct);
        if (!myOption.Content.Has(DownloadContent.AiSubtitle) && subtitleInfo.Count != 0)
        {
            Log("跳过下载 AI 字幕");
            subtitleInfo = [.. subtitleInfo.Where(s => !s.Lan.StartsWith("ai-"))];
        }

        // 各语言字幕互不依赖，并行下载；每份字幕独立重试，耗尽仅跳过该语言，不影响其他字幕与音视频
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
                MoveSubtitleToOutput(s, ctx, pageCtx, !myOption.Content.Has(DownloadContent.Video));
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

        // 仅把成功写入的字幕交回上层，供混流内嵌与收尾逻辑使用
        return [.. subtitleInfo.Where(s => !string.IsNullOrEmpty(s.Path))];
    }

    private static void MoveSubtitleToOutput(Subtitle s, WorkContext ctx, PageContext pageCtx, bool audioOnly)
    {
        var outSubPath = SavePath.Build(ctx, pageCtx, null, null);
        // 产物扩展名随混流方式/内容集：纯音频与 mkv 容器须与混流产物一致，否则字幕挂在 .mp4 基底
        outSubPath = MuxFinish.ToOutputPath(outSubPath, ctx.Run.Mux, !audioOnly);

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

    internal static async Task<bool> DownloadDanmakuAsync(DownloadSession session, string savePath, CancellationToken ct = default)
    {
        var (myOption, ctx, pageCtx, _, _, _) = session;
        var p = pageCtx.Page;
        var danmakuXmlPath = Path.ChangeExtension(savePath, ".xml");
        var danmakuAssPath = Path.ChangeExtension(savePath, ".ass");

        // comment.bilibili.com 的 XML 端点无论是否携带 Accept-Encoding 都强制返回 deflate 压缩内容
        //（bilibili-API-collect/docs/danmaku/danmaku_xml.md），必须经带自动解压的 AppHttpClient 获取
        // 通用下载器为媒体流关闭了自动解压，aria2c 亦无解压能力，二者写入的都是压缩原始字节
        // 空响应即该视频没有弹幕，不写入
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

        // 仅有弹幕（d）而无音视频时，弹幕写入即中止；有音视频则继续走下载流程
        if (myOption.Content.HasAny(DownloadContent.Audio | DownloadContent.Video))
        {
            return false;
        }

        MuxFinish.TryDeleteEmptyDir(pageCtx.TempDir);

        return true;
    }
}
