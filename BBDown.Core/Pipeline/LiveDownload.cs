using System;
using System.Diagnostics;
using System.IO;
using System.Threading;
using System.Threading.Tasks;

using BBDown.Core.Download;
using BBDown.Core.Entity;
using BBDown.Core.Live;
using BBDown.Core.Util;
using BBDown.Core.Workflow;

using static BBDown.Core.Logger;

namespace BBDown.Core.Pipeline;

/// <summary>
/// 直播录制编排。与音视频下载链路完全独立：直播没有分 P、没有可枚举的清晰度轨道、没有确定的总大小
/// 走 WorkContext 那套只会处处不适配。分流点在 <c>Program.RunApp</c>
/// </summary>
public static class LiveDownload
{
    /// <summary>
    /// 录制一个直播间
    /// </summary>
    /// <param name="myOption">下载请求</param>
    /// <param name="target">直播间定位符</param>
    /// <param name="sink">元数据与产物回调</param>
    /// <param name="ct">取消令牌</param>
    public static async Task RunAsync(DownloadRequest myOption, LiveTarget target, PipelineSink sink = default, CancellationToken ct = default)
    {
        // 先按输入串占住房间：原样重发同一地址的第二次录制在此就被拒，不进后面的网络请求与文件准备
        using var stopCts = new CancellationTokenSource( );
        using var inputScope = LiveSignal.Register(target.SessionId, stopCts);

        // 录了几小时才发现没有 ffmpeg 是不接受的，开录前就要探测
        var tools = WorkSetup.ResolveToolPaths(myOption);
        var workDir = WorkSetup.ResolveWorkDir(myOption);

        var cfg = WorkSetup.ResolveConfig(myOption, ApiType.Web);

        Log("获取直播间信息...");
        var room = await LiveFetcher.FetchRoomAsync(target, cfg, ct);
        // 真实房间号与输入串是同一房间的两种写法（短号 / 长号），一并占位才不会被别名绕过互斥。
        // 真实房间号要等 room_init 换算，发起前无从得知，只能到这里补占；
        // 输入串已被本次的停止源占用，Register 对同源占位幂等，其余占用仍然拒绝
        using var roomScope = LiveSignal.Register(room.SessionId, stopCts, target.SessionId);

        Log($"直播间：{room.RoomId}{(string.IsNullOrEmpty(room.ShortId) || room.ShortId == "0" ? "" : $"（短号 {room.ShortId}）")}");
        Log($"主播：{room.Uname}");
        Log($"标题：{room.Title}");
        // serve 等宿主的任务约定回填（标题 / 保存路径），CLI 传 default 无回调
        sink.Meta?.Invoke(new VInfo
        {
            Title = room.Title,
            Desc = "",
            Pic = "",
            PubTime = 0,
            PagesInfo = [],
        });

        if (room.Encrypted && !room.PwdVerified)
        {
            throw new InvalidOperationException("该直播间已加密，需要密码才能观看，无法录制");
        }

        if (!room.IsLiving)
        {
            throw new InvalidOperationException(room.LiveStatus == 2
                ? "该直播间正在轮播（非真实开播），不予录制"
                : "主播当前未开播");
        }

        var probe = await LiveFetcher.FetchPlayInfoAsync(room.RoomId, myOption.LiveQuality, cfg, ct)
            ?? throw new InvalidOperationException("未获取到可用的直播流地址");
        if (probe.Degraded)
        {
            LogWarn($"请求 {LiveQuality.Describe(myOption.LiveQuality)} 未获批准，服务端下发 {LiveQuality.Describe(probe.ActualQn)}（未登录或非大会员时常见）");
        }

        var codec = probe.Candidates[0].CodecName;
        var outPath = LiveFileNaming.EnsureUnique(Path.Combine(workDir, LiveFileNaming.BuildBaseName(room.Uname, room.Title, DateTime.Now) + ".mp4"));
        // 分段与成品同名，EnsureUnique 加的 -2 后缀也要跟着带上，否则并发录同一场会互相覆盖分段
        var destPathWithoutExtension = Path.Combine(Path.GetDirectoryName(outPath)!, Path.GetFileNameWithoutExtension(outPath));

        Log($"清晰度：{LiveQuality.Describe(probe.ActualQn)}（{codec}）");
        Log($"输出文件：{outPath}");
        LogColor("开始录制。按 Ctrl+Break 停止录制并合并；按 Ctrl+C 直接中断（保留分段，不合并）");

        using var recordCts = CancellationTokenSource.CreateLinkedTokenSource(ct, stopCts.Token);

        // 直播无总量：Ratio 恒 0，detail 记录时长 / 分段 / 清晰度，体积与速度取自样本字段
        var qualityText = $"{LiveQuality.Describe(probe.ActualQn)}({codec})";
        var totalBytes = 0L;
        var segmentIndex = 0;
        var elapsed = Stopwatch.StartNew( );
        LiveRecordResult result;
        using (ProgressBus.BeginStage("录制"))
        using (var sampler = new ProgressSampler((_, delta) =>
            ProgressBus.Publish(0, delta, delta / ProgressSampler.SampleInterval.TotalSeconds,
                $"录制中 {elapsed.Elapsed:hh\\:mm\\:ss} | 分段 {segmentIndex} | {qualityText}")))
        {
            var recorder = new LiveRecorder(
                (qn, token) => LiveFetcher.FetchPlayInfoAsync(room.RoomId, qn, cfg, token),
                (candidate, partPath, token) => LiveSegmentWriter.WriteAsync(candidate.Url, partPath, cfg.Cookie,
                    bytes => sampler.Report(Interlocked.Add(ref totalBytes, bytes)), token),
                onSegmentStart: index => segmentIndex = index);

            result = await recorder.RunAsync(destPathWithoutExtension, myOption.LiveQuality, recordCts.Token, ct);
        }

        Log($"录制结束（{Describe(result.Reason)}），共 {result.Segments.Count} 个分段，正在合并...");
        // 合并只受 SIGINT 影响：SIGQUIT 的约定就是「停录并合并」，把 stopCts 传进来会让 ffmpeg 立刻被杀
        if (!await LiveMuxer.MergeSegmentsAsync(result.Segments, outPath, result.CodecName, tools, ct))
        {
            throw new InvalidOperationException("合并失败，分段文件已保留");
        }

        Log($"已保存：{outPath}");
        sink.Saved?.Invoke(outPath);
    }

    private static string Describe(LiveStopReason reason)
    {
        return reason switch
        {
            LiveStopReason.UserStopped => "用户停止",
            LiveStopReason.StreamEnded => "主播已下播",
            LiveStopReason.TooManyFailures => "连续重连失败",
            LiveStopReason.DiskError => "磁盘写入失败",
            _ => reason.ToString( )
        };
    }
}
