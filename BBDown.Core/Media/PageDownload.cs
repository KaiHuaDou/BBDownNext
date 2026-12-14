using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

using BBDown.Core.Download;
using BBDown.Core.Entity;
using BBDown.Core.Mux;

using static BBDown.Core.Logger;
using static BBDown.Core.Parser;
using static BBDown.Core.Util.RetryUtil;
using static BBDown.Core.Util.Utils;

namespace BBDown.Core.Media;

internal static class PageDownload
{
    internal static async Task<PageOutcome> RunAsync(Page p, DownloadRequest myOption, WorkContext ctx, List<Page> selectedPagesInfo, PipelineSink sink = default, CancellationToken ct = default)
    {
        var plan = new PagePlan(myOption.Content, myOption.OnlyShowInfo);
        var pageCtx = BuildPageContext(p, ctx, selectedPagesInfo);
        return plan.Resolve
            ? await RunMediaAsync(p, myOption, ctx, pageCtx, plan, sink, ct)
            : await RunAssetsAsync(p, myOption, ctx, pageCtx, plan, sink, ct);
    }

    // 附属产物路径：只请求各自接口，不取播放地址，也不打印轨道
    private static async Task<PageOutcome> RunAssetsAsync(Page p, DownloadRequest myOption, WorkContext ctx, PageContext pageCtx, PagePlan plan, PipelineSink sink, CancellationToken ct)
    {
        // 只选了 o / C / m 时没有任何文件要写
        if (!plan.Assets)
        {
            return PageOutcome.None( );
        }

        // 只有 s / S 需要 player：字幕清单来自该接口，取不到时 SubUtil 按其它候选回退
        var player = plan.Player
            ? await PlayerV2.FetchAsync(p.Cid, p.Aid, ctx.Fetch.Cfg, ct)
            : PlayerMeta.Empty;
        var session = new DownloadSession(myOption, ctx, pageCtx, [], BuildDownloadConfig(myOption, ctx.Fetch.Cfg, ctx.Run.Tools), sink)
        {
            PlayerSubtitles = player.Subtitles,
        };

        if (plan.Subtitles)
        {
            // 返回的字幕清单只供混流内嵌，本路径没有混流
            _ = await PageAssets.PrepareSubtitlesAsync(session, ct);
        }

        await PageAssets.WriteAsync(session, SavePath.Build(ctx, pageCtx, null, null), plan, ct);
        MuxFinish.TryDeleteEmptyDir(pageCtx.TempDir);
        return PageOutcome.None( );
    }

    // 媒体路径：解析、选轨、附属产物、下载与混流；playurl 不可用时整 P 失败
    private static async Task<PageOutcome> RunMediaAsync(Page p, DownloadRequest myOption, WorkContext ctx, PageContext pageCtx, PagePlan plan, PipelineSink sink, CancellationToken ct)
    {
        // 拉播放信息 + 解析是整 P 的必要前置，单独包一层重试（耗尽则整 P 失败）；试看判定在重试外，充电权限不会因重试改变
        var (playerInfo, parsedResult) = await RetryAsync(async ( ) =>
        {
            var playerTask = PlayerV2.FetchAsync(p.Cid, p.Aid, ctx.Fetch.Cfg, ct);
            var parsedTask = ExtractTracksAsync(ctx.Fetch.FetchedId, p.Aid, p.Cid, p.EpId,
                myOption.Api, ctx.Run.FirstEncoding, ctx.Fetch.Cfg, ct: ct);
            var info = await playerTask;
            var result = await parsedTask;
            return (info, result);
        }, myOption.MaxRetry, $"P{p.Index} 解析", ct, ex => ShouldRetry(ex, ct));

        p.Points = playerInfo.Points.Count != 0 ? playerInfo.Points : parsedResult.ExtraPoints;
        if (Config.DebugLog)
        {
            File.WriteAllText(Path.Combine(ctx.Run.WorkDir, $"debug_{DateTime.Now:yyyyMMddHHmmssfff}.json"), parsedResult.RawResponse);
        }

        pageCtx = ApplyPreview(pageCtx, playerInfo, parsedResult, myOption);

        // 先以空字幕占位建好 session（此时 pageCtx 已含最终 IsPreview 标记），再交给字幕准备填充
        // 播放器接口返回的字幕清单转交字幕链路：默认内容位含字幕，否则同一接口每页要请求两次
        var session = new DownloadSession(myOption, ctx, pageCtx, [], BuildDownloadConfig(myOption, ctx.Fetch.Cfg, ctx.Run.Tools), sink)
        {
            PlayerSubtitles = playerInfo.Subtitles,
        };

        if (plan.MuxCover)
        {
            await PageAssets.PrepareMuxCoverAsync(session, ct);
        }

        if (plan.Subtitles)
        {
            session = session with { Subtitles = await PageAssets.PrepareSubtitlesAsync(session, ct) };
        }

        var prepared = await PrepareMediaAsync(parsedResult, session, plan, ct);
        if (prepared is null)
        {
            return PageOutcome.None( );
        }

        await PageAssets.WriteAsync(session, prepared.SavePath, plan, ct);

        var outcome = prepared switch
        {
            PreparedDash dash => await DashDownload.RunAsync(dash, session, ct),
            PreparedFlv flv => await FlvDownload.RunAsync(flv, session, ct),
            _ => throw new UnreachableException( ),
        };

        // 试看片段不写归档，否则用户日后拿到充电权限重跑会被 CheckArchive 静默跳过
        if (pageCtx.IsPreview)
        {
            outcome = outcome with { Preview = true };
        }

        if (!outcome.NoProduct && !string.IsNullOrWhiteSpace(outcome.SavePath))
        {
            sink.Saved?.Invoke(outcome.SavePath);
        }

        return outcome;
    }

    // 试看判定：充电专属稿件下发明显短于完整时长的片段。--info-only 只提示不中止，
    // 其余情况按 --allow-preview 决定是否带 [试看] 前缀产出
    private static PageContext ApplyPreview(PageContext pageCtx, PlayerMeta playerInfo, ParsedResult parsedResult, DownloadRequest myOption)
    {
        var p = pageCtx.Page;
        if (!IsTruncatedPreview(playerInfo.UpowerExclusive, p.Dur, parsedResult.Duration))
        {
            return pageCtx;
        }

        LogWarn(string.IsNullOrEmpty(playerInfo.UpowerTitle) ? "充电专属视频" : playerInfo.UpowerTitle);
        LogWarn($"当前账号未充电该 UP 主，只能获取 {FormatTime(parsedResult.Duration, true)} 的试看片段（完整视频 {FormatTime(p.Dur, true)}）", false);
        if (myOption.OnlyShowInfo)
        {
            LogWarn("当前仅输出信息，不受影响", false);
            return pageCtx;
        }

        if (myOption.AllowPreview)
        {
            return pageCtx with { IsPreview = true };
        }

        throw new ChargedPreviewException($"P{p.Index}（{p.Aid}）为充电视频试看片段，已跳过。");
    }

    // 解析结果 → DASH / FLV 的媒体准备；两者都不命中说明响应正常但没有轨道
    private static async Task<PreparedMedia?> PrepareMediaAsync(ParsedResult parsedResult, DownloadSession session, PagePlan plan, CancellationToken ct)
    {
        if ((parsedResult.VideoTracks.Count != 0 || parsedResult.AudioTracks.Count != 0) && parsedResult.Clips.Count == 0)
        {
            return await DashDownload.PrepareAsync(parsedResult, session, plan, ct);
        }

        if (parsedResult.Clips.Count != 0 && parsedResult.Dfns.Count != 0)
        {
            return await FlvDownload.PrepareAsync(parsedResult, session, plan, ct);
        }

        // 必须抛异常而非静默返回，否则整个任务以「成功」退出（退出码 0），脚本无法感知失败
        // 抛出后由外层重试（瞬态限流可自愈）并在重试耗尽后上报为分 P 失败
        LogError("解析此分 P 失败（使用 --debug 以查看详细信息）");
        if (parsedResult.RawResponse.Length < 100)
        {
            LogError(parsedResult.RawResponse);
        }

        LogDebug("{0}", parsedResult.RawResponse);
        throw new InvalidOperationException($"P{session.PageCtx.Page.Index} 解析此分 P 失败（未解析到任何音视频轨道）");
    }

    // 只有用户真的取消了（ct 已请求取消）才判定为取消；HttpClient 超时等瞬态故障被包装成
    // OperationCanceledException 但用户令牌并未取消，必须当作可重试的失败
    internal static bool IsCancellation(Exception ex, CancellationToken ct)
    {
        if (!ct.IsCancellationRequested)
        {
            return false;
        }

        return ex is OperationCanceledException
               || (ex is AggregateException agg && agg.InnerExceptions.Any(e => e is OperationCanceledException));
    }

    // 充电权限、播放限制与试看判定都不会因为重试而改变，重试只会让用户白等两轮退避
    internal static bool ShouldRetry(Exception ex, CancellationToken ct)
    {
        return !IsCancellation(ex, ct) && ex is not (ChargedPreviewException or PreviewOnlyException or PlayRestrictedException);
    }

    // 双条件：稿件确为充电专属（is_upower_exclusive 是稿件属性，与账号无关），且 playurl 下发时长明显短于 view 声称的完整时长
    // 30 秒下限用于避开 timelength(ms) 与 duration(整秒) 的固有封装误差；真实试看片段与完整稿件差距动辄数十分钟
    internal static bool IsTruncatedPreview(bool upowerExclusive, int fullDuration, int actualDuration)
    {
        return upowerExclusive && fullDuration > 0 && actualDuration > 0
               && actualDuration < fullDuration * 0.9 && fullDuration - actualDuration >= 30;
    }

    internal static PageContext BuildPageContext(Page p, WorkContext ctx, List<Page> selectedPagesInfo)
    {
        var vInfo = ctx.Fetch.VInfo!;
        var coverUrl = ResolveCoverUrl(vInfo, p);
        var selectedPagesCount = selectedPagesInfo.Count;
        var tempDir = ctx.AidDir(p.Aid);
        // 共用同一封面 URL 的分集多于一个时不删除：删的是共享文件，否则后续分集会重新下载
        var sharedCover = selectedPagesInfo.Count(x => ResolveCoverUrl(vInfo, x) == coverUrl) > 1;
        return new PageContext(
            Page: p,
            // 原始标题，写入前统一交给 GetValidFileName 清洗；这里保持原样是因为它还要写进容器元数据
            Title: vInfo.Title,
            Desc: string.IsNullOrEmpty(p.Desc) ? vInfo.Desc : p.Desc,
            EpisodeTitle: BuildEpisodeTitle(p, selectedPagesCount, vInfo.IsBangumi, vInfo.IsBangumiEnd),
            TempDir: tempDir,
            VideoPath: Path.Combine(tempDir, $"{p.Aid}.P{p.Index}.{p.Cid}.mp4"),
            AudioPath: Path.Combine(tempDir, $"{p.Aid}.P{p.Index}.{p.Cid}.m4a"),
            // 封面按 URL 派生路径、落到共享目录：同 URL 的分集命中 PageAssets 的 File.Exists 短路只下载一次
            //（番剧/课程整季共用 vInfo.Pic、合集复用封面、多 P 视频均受益）
            CoverPath: Path.Combine(ctx.Run.WorkDir, ".covers", $"{CoverKey(coverUrl)}.jpg"),
            CoverUrl: coverUrl,
            PubTime: vInfo.PubTime,
            PagesCount: selectedPagesCount,
            DeleteCoverAfterMux: ShouldDeleteCover(p, selectedPagesInfo, sharedCover));
    }

    internal static string BuildEpisodeTitle(Page p, int pagesCount, bool isBangumi, bool isBangumiEnd)
    {
        return pagesCount > 1 || (isBangumi && !isBangumiEnd) ? p.Title : "";
    }

    // 封面 URL 解析：集合类（合集/收藏夹/空间/稍后再看）的 Pic 为空，退回每页 Cover；其余取整季/视频封面
    internal static string ResolveCoverUrl(VInfo vInfo, Page p)
    {
        return vInfo.Pic is { Length: 0 } ? p.Cover ?? "" : vInfo.Pic;
    }

    // 封面 URL → 稳定文件名：FNV-1a 64 位 → 16 进制，AOT 兼容、无反射/加密哈希
    internal static string CoverKey(string url)
    {
        if (url.Length == 0)
        {
            return "empty";
        }

        const ulong offset = 1469598103934665603;
        const ulong prime = 1099511628211;
        var hash = offset;
        foreach (var ch in url)
        {
            hash ^= ch;
            hash *= prime;
        }

        return hash.ToString("x");
    }

    internal static bool ShouldDeleteCover(Page p, List<Page> selectedPagesInfo, bool sharedCover)
    {
        return !sharedCover
            && (selectedPagesInfo.Count == 1
                || p.Index == selectedPagesInfo[^1].Index
                || p.Aid != selectedPagesInfo[^1].Aid);
    }

    internal static DownloadConfig BuildDownloadConfig(DownloadRequest myOption, AppConfig cfg, ToolPaths tools)
    {
        return new DownloadConfig
        {
            UseAria2c = myOption.UseAria2c,
            Aria2cArgs = myOption.Aria2cArgs,
            NoForceHttp = myOption.NoForceHttp,
            SingleThread = myOption.SingleThread,
            Aria2cPath = tools.Aria2c,
            Cookie = cfg.Cookie,
        };
    }
}
