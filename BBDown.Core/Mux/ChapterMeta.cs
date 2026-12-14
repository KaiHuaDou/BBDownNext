using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;

using BBDown.Core.Download;
using BBDown.Core.Entity;
using BBDown.Core.Util;

using static BBDown.Core.Logger;
using static BBDown.Core.Util.Utils;

namespace BBDown.Core.Mux;

/// <summary>
/// 章节元数据：FFMETADATA 与 MP4Box 文本
/// </summary>
public static partial class ChapterMeta
{
    /// <summary>
    /// 生成 FFMETADATA 章节文本
    /// </summary>
    /// <param name="points">分段（看点）列表</param>
    public static string GetFFmpegMetaString(List<ViewPoint> points)
    {
        StringBuilder sb = new( );
        sb.AppendLine(";FFMETADATA");
        foreach (var p in points)
        {
            const int Time = 1000;
            sb.AppendLine("[CHAPTER]");
            sb.AppendLine($"TIMEBASE=1/{Time}");
            sb.AppendLine($"START={p.Start * Time}");
            sb.AppendLine($"END={p.End * Time}");
            sb.AppendLine($"title={p.Title}");
            sb.AppendLine( );
        }

        return sb.ToString( );
    }

    /// <summary>
    /// 生成 metadata 文件，用于 mp4box 混流章节信息
    /// </summary>
    public static string GetMp4boxMetaString(List<ViewPoint> points)
    {
        StringBuilder sb = new( );
        foreach (var p in points)
        {
            sb.AppendLine($"{FormatTime(p.Start, true)} {p.Title}");
        }

        return sb.ToString( );
    }

    /// <summary>
    /// 检测 FFmpeg 是否识别杜比视界
    /// </summary>
    public static async Task<bool> CheckFFmpegDOVIAsync(ToolPaths tools, CancellationToken ct = default)
    {
        try
        {
            using var process = new Process
            {
                StartInfo = new ProcessStartInfo
                {
                    FileName = tools.Ffmpeg,
                    Arguments = "-version",
                    UseShellExecute = false,
                    RedirectStandardError = true,
                    RedirectStandardOutput = true,
                    CreateNoWindow = true
                }
            };
            process.Start( );

            // 先挂异步读再等退出：同步 ReadToEnd 先于 WaitForExit 会让超时守卫形同虚设
            // （进程挂起时 ReadToEnd 永久阻塞，永远走不到超时分支）
            // 读缓冲用 None：进程已退出后读取剩余输出是即时操作，不应被取消打断
            var stdoutTask = process.StandardOutput.ReadToEndAsync(CancellationToken.None);
            var stderrTask = process.StandardError.ReadToEndAsync(CancellationToken.None);

            using var timeout = CancellationTokenSource.CreateLinkedTokenSource(ct);
            timeout.CancelAfter(TimeSpan.FromSeconds(50));
            try
            {
                await process.WaitForExitAsync(timeout.Token);
            }
            catch (OperationCanceledException)
            {
                // 超时或用户取消都必须杀掉进程，否则挂起的 ffmpeg 带着管道句柄成为孤儿进程
                TryKill(process);
                if (ct.IsCancellationRequested)
                {
                    throw;
                }

                LogDebug("探测 FFmpeg 杜比视界支持超时（50 秒），按不支持处理");
                return false;
            }

            var info = await stdoutTask + Environment.NewLine + await stderrTask;
            var match = LibavutilRegex( ).Match(info);
            // 杜比视界探测需要 FFmpeg 5.0+（libavutil 57+）；正则只取主版本号即可
            return match.Success && Convert.ToInt32(match.Groups[1].Value) >= 57;
        }
        catch (Exception ex)
        {
            LogDebug("探测 FFmpeg 杜比视界支持失败：{0}", ex.Message);
        }

        return false;
    }

    private static void TryKill(Process process)
    {
        try
        {
            process.Kill( );
            process.WaitForExit( );
        }
        catch { }
    }

    [GeneratedRegex("libavutil\\s+(\\d+)\\.")]
    private static partial Regex LibavutilRegex( );
}
