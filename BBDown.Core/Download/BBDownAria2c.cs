using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

using BBDown.Core.Util;

using static BBDown.Core.Logger;

namespace BBDown.Core.Download;

internal static class BBDownAria2c
{
    // 退出码含可读信息；非零必须显式抛出，调用方据此判定下载失败而非静默继续
    internal static async Task RunAsync(string command, List<string> args, CancellationToken ct = default)
    {
        using Process p = new( );
        p.StartInfo.UseShellExecute = false;
        p.StartInfo.RedirectStandardOutput = false;
        p.StartInfo.FileName = command;
        foreach (var arg in args)
        {
            p.StartInfo.ArgumentList.Add(arg);
        }

        try
        {
            p.Start( );
        }
        catch (Win32Exception ex)
        {
            // 启动失败（未安装 / 路径错误）与退出码非零是两种独立失败，调用方统一按 InvalidOperationException 判定下载失败
            throw new InvalidOperationException($"无法启动 {command}：请确认已安装 aria2c，或用 --aria2c-path 指定路径", ex);
        }
        // 6h 进程级超时：防 aria2c 僵死长期占住并发槽。硬超时触发时杀进程并抛 TimeoutException
        // 与用户取消（ct 由调用方触发）区分开
        using var hardStop = new CancellationTokenSource(TimeSpan.FromHours(6));
        using var linked = CancellationTokenSource.CreateLinkedTokenSource(ct, hardStop.Token);
        await using var _ = linked.Token.Register(( ) =>
        {
            // aria2c 会派生子进程，只杀直接进程会留下继续占用带宽与文件句柄的孤儿
            try { p.Kill(true); }
            catch (Exception ex)
            {
                // 进程可能已自行退出或句柄失效：杀不掉只影响清理彻底性，留调试痕迹即可
                LogDebug("aria2c 终止失败：{0}", ex.Message);
            }
        });
        try
        {
            await p.WaitForExitAsync(linked.Token);
        }
        catch (OperationCanceledException) when (hardStop.IsCancellationRequested)
        {
            throw new TimeoutException("aria2c 下载超时（6h 上限），已终止");
        }

        if (p.ExitCode != 0)
        {
            var message = $"aria2c 下载失败（退出码 {p.ExitCode}）：{DescribeExitCode(p.ExitCode)}";
            // 传输类退出码归入远端失败，上层据此改回原始地址重试；文件类错误换地址也无济于事
            if (IsTransportExitCode(p.ExitCode))
            {
                throw new DownloadTransportException(message);
            }

            throw new InvalidOperationException(message);
        }
    }

    private static bool IsTransportExitCode(int code)
    {
        return code is 2 or 3 or 4 or 6;
    }

    private static string DescribeExitCode(int code)
    {
        return code switch
        {
            1 => "未知错误",
            2 => "超时",
            3 => "资源未找到",
            4 => "连续未找到资源（达到 --max-file-not-found）",
            5 => "下载速度过慢被中止",
            6 => "网络问题",
            7 => "存在未完成的下载",
            8 => "服务器不支持续传",
            9 => "磁盘空间不足",
            10 => "分片长度与控制文件不一致",
            13 => "文件已存在",
            14 => "重命名文件失败",
            15 => "无法打开已存在的文件",
            16 => "无法创建或截断文件",
            17 => "文件 I/O 错误",
            18 => "无法创建目录",
            19 => "名称解析失败",
            22 => "HTTP 响应头异常",
            23 => "重定向次数过多",
            24 => "HTTP 授权失败",
            _ => "未知错误",
        };
    }

    internal static List<string> BuildArgs(string url, string path, string extraArgs, string cookie, bool singleThread = false,
 int connections = 16)
    {
        List<string> args =
        [
            "--auto-file-renaming=false", "--download-result=hide", "--allow-overwrite=true", "--continue=true",
            "--console-log-level=warn", singleThread ? "-x1" : $"-x{connections}", singleThread ? "-s1" : $"-s{connections}", "-j16", "-k5M"
        ];
        if (!BiliHeaders.IsAndroidPlatformUrl(url))
        {
            args.Add($"--header=Referer: {BiliApi.Site}");
        }

        args.Add("--header=User-Agent: Mozilla/5.0");
        args.Add($"--header=Cookie: {cookie}");
        args.AddRange(SplitArgs(extraArgs));

        var dir = Path.GetDirectoryName(path);
        args.AddRange([url, "-d", string.IsNullOrEmpty(dir) ? "." : dir, "-o", Path.GetFileName(path)]);
        return args;
    }

    /// <summary>
    /// 把 --aria2c-args 的自由文本切成 argv，支持单双引号包裹含空格的片段
    /// </summary>
    internal static List<string> SplitArgs(string input)
    {
        if (input is null)
        {
            return [];
        }

        List<string> result = [];
        var current = new StringBuilder( );
        var quote = '\0';
        var quoted = false;

        foreach (var c in input)
        {
            if (quote != '\0')
            {
                if (c == quote)
                {
                    quote = '\0';
                }
                else
                {
                    current.Append(c);
                }
            }
            else if (c is '"' or '\'')
            {
                quote = c;
                quoted = true;
            }
            else if (char.IsWhiteSpace(c))
            {
                if (quoted || current.Length != 0)
                {
                    result.Add(current.ToString( ));
                    current.Clear( );
                    quoted = false;
                }
            }
            else
            {
                current.Append(c);
            }
        }

        if (quoted || current.Length != 0)
        {
            result.Add(current.ToString( ));
        }

        return result;
    }
}
