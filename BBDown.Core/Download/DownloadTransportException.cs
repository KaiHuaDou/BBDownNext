using System;

namespace BBDown.Core.Download;

/// <summary>
/// 下载传输失败（远端侧）：与本地 IO 错误区分开，调用方据此决定是否换地址重试
/// </summary>
public sealed class DownloadTransportException : Exception
{
    public DownloadTransportException( ) { }

    public DownloadTransportException(string message) : base(message) { }

    public DownloadTransportException(string message, Exception innerException) : base(message, innerException) { }
}
