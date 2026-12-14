using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;

using static BBDown.Core.Logger;

namespace BBDown.Core.Util;

/// <summary>
/// 无状态工具：格式化、路径与进程调用
/// </summary>
public static partial class Utils
{
    /// <summary>
    /// 输入一堆已存在的文件，合并到新文件
    /// </summary>
    public static void CombineMultipleFilesIntoSingleFile(string[] files, string outputFilePath)
    {
        if (files.Length == 0)
        {
            return;
        }

        if (files.Length == 1)
        {
            FileInfo fi = new(files[0]);
            fi.MoveTo(outputFilePath, true);
            return;
        }

        if (!Directory.Exists(Path.GetDirectoryName(outputFilePath)))
        {
            Directory.CreateDirectory(Path.GetDirectoryName(outputFilePath)!);
        }

        var inputFilePaths = files;
        using var outputStream = File.Create(outputFilePath);
        foreach (var inputFilePath in inputFilePaths)
        {
            if (inputFilePath.Length == 0)
            {
                continue;
            }

            using var inputStream = File.OpenRead(inputFilePath);
            // Buffer size can be passed as the second argument.
            inputStream.CopyTo(outputStream);
        }
    }

    /// <summary>
    /// 按 APP_DIR → PATH 的顺序查找可执行文件。刻意不搜索当前工作目录
    /// 否则在下载目录里放一个同名程序即可劫持 ffmpeg/aria2c 调用
    /// </summary>
    public static string? FindExecutable(params string[] names)
    {
        var envPath = Environment.GetEnvironmentVariable("PATH")?.Split(Path.PathSeparator) ?? [];
        return FindExecutableIn(new[] { AppEnv.AppDir }.Concat(envPath), names);
    }

    // 在指定目录序列中找第一个存在且可执行的文件；目录序列由调用方决定，纯函数便于单测
    internal static string? FindExecutableIn(IEnumerable<string> dirs, params string[] names)
    {
        var fileExt = OperatingSystem.IsWindows( ) ? ".exe" : "";
        return dirs.Where(dir => !string.IsNullOrWhiteSpace(dir))
            .SelectMany(dir => names.Select(name => Path.Combine(dir, name + fileExt)))
            .FirstOrDefault(path => File.Exists(path) && HasExecutableBit(path));
    }

    // Unix 上仅当任意执行位（user/group/other）置位才视为可用，避免 PATH 中同名但不可执行的文件被误选
    private static bool HasExecutableBit(string path)
    {
        if (OperatingSystem.IsWindows( ))
        {
            return true;
        }

        var mode = File.GetUnixFileMode(path);
        return (mode & (UnixFileMode.UserExecute | UnixFileMode.GroupExecute | UnixFileMode.OtherExecute)) != 0;
    }

    /// <summary>
    /// 把字节数格式化为可读体积
    /// </summary>
    /// <param name="fileSize">字节数</param>
    public static string FormatFileSize(double fileSize)
    {
        return fileSize switch
        {
            < 0 => throw new ArgumentOutOfRangeException(nameof(fileSize)),
            >= 1024 * 1024 * 1024 => $"{fileSize / (1024 * 1024 * 1024):########0.00} GB",
            >= 1024 * 1024 => $"{fileSize / (1024 * 1024):####0.00} MB",
            >= 1024 => $"{fileSize / 1024:####0.00} KB",
            _ => $"{fileSize} bytes"
        };
    }

    // delta 为采样周期内新增字节数，seconds 为采样周期时长，折算成每秒速率
    /// <summary>
    /// 把速度格式化为可读字符串
    /// </summary>
    /// <param name="delta">时间窗口内新增的字节数</param>
    /// <param name="seconds">时间窗口长度，秒</param>
    public static string FormatSpeed(long delta, double seconds)
    {
        if (seconds <= 0)
        {
            return "0 B/s";
        }

        return $"{FormatFileSize((long) (delta / seconds))}/s";
    }

    // 汇总进异常 / 日志的条目列表可能达数万项（收藏夹、动态、投稿列表全失败），直接 Join 会形成 MB 级单条消息
    // 只列前 maxShown 项并附总数
    /// <summary>
    /// 拼接若干文本并限制显示宽度，超出以省略号结尾
    /// </summary>
    /// <param name="items">待拼接的文本</param>
    /// <param name="separator">分隔符</param>
    /// <param name="maxShown">最多显示的条目数</param>
    public static string FormatBounded(IEnumerable<string> items, string separator, int maxShown)
    {
        var list = items as IReadOnlyList<string> ?? [.. items];
        return list.Count <= maxShown
            ? string.Join(separator, list)
            : string.Join(separator, list.Take(maxShown)) + $"...（共 {list.Count} 条）";
    }

    // AggregateException.Message 会全量拼接全部内层消息，条数大时同样形成 MB 级文本；此处有界展开
    /// <summary>
    /// 把异常展开为单行文案
    /// </summary>
    /// <param name="e">异常</param>
    /// <param name="maxShown">内层异常展开的最大条数</param>
    public static string FormatErrorMessage(Exception e, int maxShown = 100)
    {
        return e is AggregateException aggregate
            ? FormatBounded(aggregate.InnerExceptions.Select(i => i.Message), "\n", maxShown)
            : e.Message;
    }

    /// <summary>
    /// 把秒数格式化为时分秒
    /// </summary>
    /// <param name="time">秒数</param>
    /// <param name="absolute">是否按绝对时刻输出</param>
    public static string FormatTime(int time, bool absolute = false)
    {
        var ts = TimeSpan.FromSeconds(time);
        var totalHours = (int) ts.TotalHours;
        var minutes = ts.Minutes;
        var seconds = ts.Seconds;

        if (absolute)
        {
            return $"{totalHours:D2}:{minutes:D2}:{seconds:D2}";
        }

        return totalHours == 0 ? $"{minutes:D2}m{seconds:D2}s" : $"{totalHours}h{minutes:D2}m{seconds:D2}s";
    }

    // ETA：按已完成比例线性外推剩余时间。比例过低时剩余时间发散，返回 null 表示不显示
    /// <summary>
    /// 按已用时间与进度估算剩余时间
    /// </summary>
    /// <param name="ratio">进度比例，`0`–`1`</param>
    /// <param name="elapsed">已用时间</param>
    public static string? FormatEta(double ratio, TimeSpan elapsed)
    {
        if (ratio <= 0.02)
        {
            return null;
        }

        var remaining = elapsed.TotalSeconds * (1 - ratio) / ratio;
        return FormatTime((int) Math.Ceiling(remaining));
    }

    /// <summary>
    /// 取 URL 查询串中指定参数的值。先按 <c>?</c> / <c>#</c> 截出查询串，否则路径与 fragment 里的
    /// 同名片段（如 <c>/x?a=1#p=2</c> 里的 <c>p</c>）会被误读成参数
    /// </summary>
    public static string GetQueryString(string name, string url)
    {
        var question = url.IndexOf('?');
        if (question < 0)
        {
            return "";
        }

        var query = url[(question + 1)..];
        var hash = query.IndexOf('#');
        if (hash >= 0)
        {
            query = query[..hash];
        }

        foreach (var pair in query.Split('&', StringSplitOptions.RemoveEmptyEntries))
        {
            var eq = pair.IndexOf('=');
            if (eq > 0 && pair.AsSpan(0, eq).Equals(name, StringComparison.OrdinalIgnoreCase))
            {
                return Uri.UnescapeDataString(pair[(eq + 1)..]);
            }
        }

        return "";
    }

    /// <summary>
    /// 带重试的文件删除：Windows 上杀软/资源管理器可能短暂持锁导致 IOException
    /// 用短暂退避重试替代 Thread.Sleep 硬等。删除失败仅记录，不抛出（避免掩盖主流程异常）
    /// </summary>
    public static void SafeDelete(string path)
    {
        if (string.IsNullOrEmpty(path))
        {
            return;
        }

        for (var attempt = 0; attempt < 3; attempt++)
        {
            try
            {
                File.Delete(path);
                return;
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                if (attempt == 2) { LogDebug("删除失败（已忽略）: {0}", path); return; }

                Thread.Sleep(50 * (attempt + 1));
            }
        }
    }

    /// <summary>
    /// 按格式串格式化 Unix 秒时间戳
    /// </summary>
    /// <param name="ts">Unix 秒</param>
    /// <param name="format">`DateTime` 格式串</param>
    public static string FormatTimeStamp(long ts, string format)
    {
        try
        {
            // 格式串由用户书写，':' 等自定义格式符按 CurrentCulture 解析（如 fi-FI 的时间分隔符是 '.'）
            // 产出的文件名会随机器区域设置漂移，故一律按不变文化格式化
            return ts == 0 ? "null" : DateTimeOffset.FromUnixTimeSeconds(ts).ToLocalTime( ).ToString(format, CultureInfo.InvariantCulture);
        }
        catch (Exception ex)
        {
            LogError($"格式化日期出错：{ex.Message}。");
            return ts.ToString( );
        }
    }

    /// <summary>运行外部程序，stderr 逐行回吐日志、stdout 逐行进调试日志，取消时杀掉子进程；返回退出码。</summary>
    public static async Task<int> RunExe(string app, List<string> args, CancellationToken ct = default)
    {
        LogDebug("{0}命令：{1}", Path.GetFileNameWithoutExtension(app), FormatArgs(args));
        using Process p = new( );
        p.StartInfo.FileName = app;
        foreach (var arg in args)
        {
            p.StartInfo.ArgumentList.Add(arg);
        }

        p.StartInfo.UseShellExecute = false;
        p.StartInfo.RedirectStandardError = true;
        // stdout 一并重定向并读空：本方法的调用点（ffmpeg / mp4box）都不消费 stdout，
        // 不重定向时子进程往 stdout 写满管道缓冲区就会永久阻塞，父进程在 WaitForExit 上挂死
        p.StartInfo.RedirectStandardOutput = true;
        p.StartInfo.StandardErrorEncoding = Encoding.UTF8;
        p.StartInfo.StandardOutputEncoding = Encoding.UTF8;
        p.ErrorDataReceived += (sendProcess, output) =>
        {
            if (!string.IsNullOrWhiteSpace(output.Data))
            {
                Log(output.Data);
            }
        };
        p.OutputDataReceived += (sendProcess, output) =>
        {
            if (!string.IsNullOrWhiteSpace(output.Data))
            {
                LogDebug(output.Data);
            }
        };
        p.Start( );
        p.BeginErrorReadLine( );
        p.BeginOutputReadLine( );
        // 子进程可能派生继承句柄的孙进程，只杀直接进程会留下占用文件与带宽的孤儿
        await using var _ = ct.Register(( ) => { try { p.Kill(true); } catch { } });
        await p.WaitForExitAsync(ct);
        return p.ExitCode;
    }

    private static string FormatArgs(List<string> args)
    {
        return string.Join(' ', args.Select(a => a.Length == 0 || a.Contains(' ') ? $"\"{a}\"" : a));
    }

    // 控制台按 cell 渲染，CJK 等 East Asian Wide 字符占 2 cell；补齐与擦行须按 cell 数计数才擦得干净
    /// <summary>
    /// 返回字符串的显示宽度，中日韩字符按 2 计
    /// </summary>
    /// <param name="text">待测文本</param>
    public static int CellWidth(string text)
    {
        var cells = 0;
        foreach (var ch in text)
        {
            cells += IsWide(ch) ? 2 : 1;
        }

        return cells;
    }

    // 常用 East Asian Wide 字符块的近似覆盖，未含罕用块与 emoji 序列
    private static bool IsWide(char ch)
    {
        return ch is (>= '\u1100' and <= '\u115F')
            or (>= '\u2E80' and <= '\u303E')
            or (>= '\u3041' and <= '\u33FF')
            or (>= '\u3400' and <= '\u4DBF')
            or (>= '\u4E00' and <= '\u9FFF')
            or (>= '\uA000' and <= '\uA4CF')
            or (>= '\uAC00' and <= '\uD7A3')
            or (>= '\uF900' and <= '\uFAFF')
            or (>= '\uFE30' and <= '\uFE4F')
            or (>= '\uFF00' and <= '\uFF60')
            or (>= '\uFFE0' and <= '\uFFE6');
    }

    /// <summary>
    /// 提取番剧/播放页面源码中 window.__INITIAL_STATE__ 内嵌的 JSON
    /// </summary>
    [GeneratedRegex("window.__INITIAL_STATE__=([\\s\\S].*?);\\(function\\(\\)")]
    public static partial Regex InitialStateRegex( );

    /// <summary>
    /// 识别 authority 带显式端口（如 http://host:8080）的 PCDN 域名
    /// </summary>
    [GeneratedRegex("://[^/]+:\\d+/")]
    public static partial Regex PcdnRegex( );
}
