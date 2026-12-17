#pragma warning disable CA2000 // 写入器由 Console 持有至进程退出

using System;
using System.IO;
using System.Text;

namespace BBDown.Cli;

internal static class ConsoleOutput
{
    public static void Configure(bool utf8)
    {
        var redirectOut = Console.IsOutputRedirected;
        var redirectError = Console.IsErrorRedirected;
        var windowsConsole = OperatingSystem.IsWindows( ) && (!redirectOut || !redirectError);
        if (!windowsConsole && !utf8)
        {
            return;
        }

        // 保留重定向端的原写入器，避免切换编码时额外写入 BOM
        var output = redirectOut && !utf8 ? Console.Out : null;
        var error = redirectError && !utf8 ? Console.Error : null;
        if (windowsConsole)
        {
            // 使用 UTF-16 时，.NET 通过 WriteConsoleW 输出，不修改控制台代码页
            Console.OutputEncoding = Encoding.Unicode;
        }

        if (redirectOut)
        {
            Console.SetOut(output ?? CreateUtf8Writer(Console.OpenStandardOutput( )));
        }

        if (redirectError)
        {
            Console.SetError(error ?? CreateUtf8Writer(Console.OpenStandardError( )));
        }
    }

    private static StreamWriter CreateUtf8Writer(Stream stream)
    {
        return new StreamWriter(stream, new UTF8Encoding(false)) { AutoFlush = true };
    }
}
