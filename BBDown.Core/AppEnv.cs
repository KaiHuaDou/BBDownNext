using System;
using System.IO;
using System.Threading;

namespace BBDown.Core;

/// <summary>
/// 进程级环境：程序目录与关停令牌
/// </summary>
public static class AppEnv
{
    // AppContext.BaseDirectory 指向入口程序集所在目录；Environment.ProcessPath 在 `dotnet BBDown.dll` 下返回宿主路径，会写错位置
    /// <summary>
    /// 程序所在目录，无尾部目录分隔符；凭据、归档与配置文件默认位于此
    /// </summary>
    public static readonly string AppDir = AppContext.BaseDirectory.TrimEnd(Path.DirectorySeparatorChar);

    // 全局取消源：Ctrl+C 时取消，令牌沿 Fetcher → Parser → HTTP → 下载 → 外部进程 全链路透传
    /// <summary>
    /// 进程关停令牌，`Ctrl+C` 时取消
    /// </summary>
    public static CancellationToken CancellationToken => cancelSource.Token;

    /// <summary>
    /// 取消进程关停令牌；一经取消不可复位
    /// </summary>
    public static void Cancel( )
    {
        cancelSource.Cancel( );
    }

    private static readonly CancellationTokenSource cancelSource = new( );
}
