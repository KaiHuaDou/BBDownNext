using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

using BBDown.Core.Download;
using BBDown.Core.Entity;
using BBDown.Core.Mux;
using BBDown.Core.Workflow;

using static BBDown.Core.Download.DownloadUtil;
using static BBDown.Core.Logger;
using static BBDown.Core.Parser;
using static BBDown.Core.Util.RetryUtil;

namespace BBDown.Core.Media;

internal static class FlvDownload
{
    // 媒体准备：交互 dfn 重解析后排序、替换 host、打印并确定保存路径；--info-only 打印后中止
    internal static async Task<PreparedFlv?> PrepareAsync(ParsedResult parsedResult, DownloadSession session, PagePlan plan, CancellationToken ct = default)
    {
        var (myOption, ctx, pageCtx, _, _, _) = session;

        if (await ResolveInteractiveDfnAsync(parsedResult, session, ct) is { } resolved)
        {
            parsedResult = resolved;
        }

        // 排序放在重解析之后：重解析返回的是新结果，接口顺序未按 -e 与升序选项排序
        parsedResult.VideoTracks = TrackSelect.SortTracks(parsedResult.VideoTracks, ctx.Run.DfnPriority, ctx.Run.EncodingPriority, myOption.VideoAscending, ctx.Run.EncodingFirst);

        // 替换 host 前留原始直链：备用 CDN 缺少部分内容（404）时改回原始地址下载
        var originalClips = parsedResult.Clips.ToArray( );
        CdnHost.Apply(myOption, parsedResult.Clips, ctx.Fetch.Cfg);

        TrackSelect.PrintFlvTracksInfo(parsedResult, parsedResult.Clips, plan.OnlyShowInfo);

        if (plan.OnlyShowInfo)
        {
            return null;
        }

        var savePath = SavePath.Build(ctx, pageCtx, parsedResult.VideoTracks.ElementAtOrDefault(0), null);
        return new PreparedFlv(parsedResult, originalClips, savePath);
    }

    // 下载、合并与混流：分段地址与保存路径已由准备阶段确定
    internal static async Task<PageOutcome> RunAsync(PreparedFlv prepared, DownloadSession session, CancellationToken ct = default)
    {
        var (myOption, ctx, pageCtx, _, _, _) = session;
        var parsedResult = prepared.ParsedResult;
        var p = pageCtx.Page;
        var clips = parsedResult.Clips;
        var selectedVideo = parsedResult.VideoTracks.ElementAtOrDefault(0);

        if (IsCodecUnsupported(selectedVideo))
        {
            LogError($"分段 (FLV) 源不含 {selectedVideo!.Codecs} 编码，请改用 -e avc 重新下载");
            return PageOutcome.None( );
        }

        if (MuxFinish.TrySkipExisting(session, prepared.SavePath) is { } skipped)
        {
            return skipped;
        }

        // 主媒体下载窗口：只有片段下载时进度条才显示（阶段内采样经 ProgressBus 上报）
        List<string> clipPaths;
        using (var stage = ProgressBus.BeginStage("下载"))
        {
            // 片段下载是整 P 必要步骤，独立重试；耗尽则整 P 失败（不影响其他分 P）
            clipPaths = await RetryAsync(
                async ( ) => await DownloadClipsAsync(clips, prepared.OriginalClips, pageCtx, session.Config, TrackIdentity.Flv(selectedVideo), ct),
                myOption.MaxRetry, $"P{p.Index} 片段", ct, ex => PageDownload.ShouldRetry(ex, ct));
        }

        Log($"下载 P{p.Index} 完毕");
        Log("开始合并分片...");
        var videoPath = pageCtx.VideoPath;
        try
        {
            // 合并分片是整 P 必要步骤，独立重试；片段在重试全部耗尽后才清理
            await RetryAsync(
                async ( ) => await Muxer.MergeFLV([.. clipPaths], videoPath, ctx.Run.Tools, ct),
                myOption.MaxRetry, $"P{p.Index} 合并分片", ct, ex => PageDownload.ShouldRetry(ex, ct));
        }
        finally
        {
            // Discard 已含目标文件与 .download 临时文件的清理
            foreach (var file in clipPaths)
            {
                Discard(file);
            }
        }

        // 非 AVC 已在上游拒绝，无 HEVC 标记；FLV 源不产出额外配音轨
        var inputs = new MuxFinish.MuxInputs(prepared.SavePath, videoPath, "", [], myOption.Mux, IsHevc: false);
        // 混流是整 P 必要收尾，独立重试；耗尽则整 P 失败（不影响其他分 P）
        return await RetryAsync(
            async ( ) => await MuxFinish.RunAsync(session, inputs, ct),
            myOption.MaxRetry, $"P{p.Index} 混流", ct, ex => PageDownload.ShouldRetry(ex, ct));
    }

    internal static bool IsCodecUnsupported(Video? video)
    {
        return video is { Codecs: "HEVC" or "AV1" };
    }

    // 交互选清晰度：按所选 dfn 重解析，保证下载的是用户所选档位
    // 返回 null 表示无需重解析（未启用交互或接口未给清晰度列表），调用方继续用现有轨道
    private static async Task<ParsedResult?> ResolveInteractiveDfnAsync(ParsedResult parsedResult, DownloadSession session, CancellationToken ct)
    {
        var (myOption, ctx, pageCtx, _, _, _) = session;
        if (!myOption.InteractiveQuality)
        {
            return null;
        }

        var dfns = parsedResult.Dfns;
        if (dfns.Count == 0)
        {
            LogWarn("FLV 源未返回清晰度列表，跳过交互选择");
            return null;
        }

        // 选项序号由 PickDfnAsync 限定在列表范围内
        var dfn = dfns[await TrackSelect.PickDfnAsync(dfns, ct)];
        var resolved = await ExtractTracksAsync(ctx.Fetch.FetchedId, pageCtx.Page.Aid, pageCtx.Page.Cid, pageCtx.Page.EpId,
            myOption.Api, ctx.Run.FirstEncoding, ctx.Fetch.Cfg, dfn, ct);
        if (pageCtx.Page.Points.Count == 0)
        {
            pageCtx.Page.Points = resolved.ExtraPoints;
        }

        return resolved;
    }

    // 分片并行下载上限：片段间并行度。片段内 downloader 并行连接与片段间并行合计不超过
    // DownloaderAdapter.MaxRangeConcurrency，避免片段间 x 片段内连接数超出 CDN 对单客户端的连接限制
    private const int MaxClipParallelism = 2;

    private static async Task<List<string>> DownloadClipsAsync(List<string> clips, string[] originalClips, PageContext pageCtx, DownloadConfig downloadConfig, TrackIdentity identity, CancellationToken ct = default)
    {
        var p = pageCtx.Page;
        var pad = string.Empty.PadRight(clips.Count.ToString( ).Length, '0');
        var clipPaths = new string[clips.Count];
        // 片段间并行与片段内连接合计不超过 DownloaderAdapter.MaxRangeConcurrency
        // 并行度下调由 with 副本保存，不改写会话级共享实例（该实例在片段下载之后仍被引用）
        var clipConfig = downloadConfig with { ParallelCount = DownloaderAdapter.MaxRangeConcurrency / MaxClipParallelism };
        var options = new ParallelOptions { MaxDegreeOfParallelism = MaxClipParallelism, CancellationToken = ct };
        await Parallel.ForEachAsync(Enumerable.Range(0, clips.Count), options, async (i, token) =>
        {
            var clipPath = Path.Combine(pageCtx.TempDir, $"{p.Aid}.P{p.Index}.{p.Cid}.{i.ToString(pad)}.mp4");
            clipPaths[i] = clipPath;
            Log($"开始下载 P{p.Index} 视频，片段（{(i + 1).ToString(pad)} / {clips.Count}）...");
            await DownloadAsync(clips[i], clipPath, clipConfig, fallbackUrl: originalClips[i], identity: identity.WithClip(i), ct: token);
        });
        return [.. clipPaths];
    }
}
