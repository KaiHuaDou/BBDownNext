#pragma warning disable CA2000 // HttpClient 构造时接管 handler 链的释放（DelegatingHandler 所有权转移是静态分析误报）

using System;
using System.IO;
using System.Net;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;

using BBDown.Core.Util;
using BBDown.Core.Workflow;

using Downloader;

namespace BBDown.Core.Download;

// downloader 库的适配层：把 DownloadService 的配置、进度事件与完成信号映射到 BBDown 的约定
// 断点续传走 downloader 的自动续传：元数据内嵌在 <path>.download 末尾，恢复时比对服务端大小
// 不一致（URL 指向的内容已变）自动删除重下
internal static class DownloaderAdapter
{
    // 分片并发上限：B 站 CDN 按客户端限制连接数，连接过多反使每条连接被限速（上游 README 同样建议 8/4 量级）
    // FLV 多片段共享同一配额（见 FlvDownload），片段间与片段内合计不超过该值
    internal const int MaxRangeConcurrency = 16;

    // 分片数按连接数的倍数切：库按「完成一片才开下一片」调度，片远多于连接时快连接轮换多片
    // 慢连接的剩余份额被切成小块，静态大分片的长尾（快连接空闲干等慢连接爬完 128MB）随之消失
    internal const int ChunksPerConnection = 4;

    // 每次网络读取的块大小：库默认 1024（1KB），读取块过小使每秒数十万次分配与系统调用挤压网络吞吐
    private const int BufferBlockSizeBytes = 64 * 1024;

    // 单块读超时与失败重试：B 站 CDN 突发停顿常见，块级超时放宽到 30 秒避免误杀慢速连接
    // CDN 断流频繁，重试次数须多于默认，5 次耗尽即取消全部兄弟分片
    private const int BlockTimeoutMs = 30_000;
    private const int MaxTryAgainOnFailure = 8;
    // 下载数据先入内存缓冲再写盘，128MB 上限限制缓冲占用
    private const long MaxMemoryBufferBytes = 128 * 1024 * 1024;
    // 分片大小下限：文件过小时自动降分片数，避免单片只剩几 KB 徒增请求开销
    private const long MinimumChunkSize = 8 * 1024 * 1024;

    // 单线程下载的最小分片数：单片时库不发 Range，部分源只认闭区间
    private const int SingleThreadChunkCount = 2;

    // 可替换：测试经 InternalsVisibleTo 注入带 stub handler 的实例
    internal static Func<string, HttpClient> HttpClientFactory { get; set; } = BuildHttpClient;

    internal static async Task RunAsync(string url, string path, DownloadConfig config, bool singleThread, bool resumable, CancellationToken ct)
    {
        // 采样回调统一走 ProgressBus：scope 由宿主任务作用域携带，阶段外（封面/弹幕等附属下载）静默忽略
        // 传字节增量即可，阶段内累计由总线按 scope 维护（同任务多轨并发不互相覆盖）
        using var progress = new ProgressSampler((ratio, delta) => ProgressBus.Publish(ratio, delta, delta / ProgressSampler.SampleInterval.TotalSeconds));
        var client = HttpClientFactory(config.Cookie);
        var options = new DownloadConfiguration
        {
            // 单片（ChunkCount=1）时库发不带 Range 的整文件请求，海外源 akamaized.net 只接受闭区间并回 403；
            // 单线程改为两片顺序下载（ParallelCount=1），每片都带闭区间 Range
            ChunkCount = singleThread ? SingleThreadChunkCount : config.ParallelCount * ChunksPerConnection,
            ParallelCount = singleThread ? 1 : config.ParallelCount,
            ParallelDownload = !singleThread,
            BufferBlockSize = BufferBlockSizeBytes,
            BlockTimeout = BlockTimeoutMs,
            MaxTryAgainOnFailure = MaxTryAgainOnFailure,
            MaximumMemoryBufferBytes = MaxMemoryBufferBytes,
            MinimumChunkSize = MinimumChunkSize,
            EnableAutoResumeDownload = resumable,
            // 跳转由 DownloadHeaderHandler 逐跳校验，库自身的自动跟随保持关闭
            RequestConfiguration = new Downloader.RequestConfiguration { AllowAutoRedirect = false },
            // 目标文件已由调用方判定不存在，此处再判断：存在即跳过而非删除重下
            FileExistPolicy = FileExistPolicy.IgnoreDownload,
            // 自定义工厂下 downloader 不接管请求头与生命周期，客户端由本层管理
            CustomHttpClientFactory = ( ) => client,
        };

        await using var downloader = new DownloadService(options);
        var tcs = new TaskCompletionSource<(Exception? Error, DownloadPackage Package)>(TaskCreationOptions.RunContinuationsAsynchronously);
        downloader.DownloadProgressChanged += (_, e) =>
            progress.Report(e.TotalBytesToReceive > 0 ? (double) e.ReceivedBytesSize / e.TotalBytesToReceive : 0, e.ReceivedBytesSize);
        downloader.DownloadFileCompleted += (_, e) => tcs.TrySetResult((e.Error, (DownloadPackage) e.UserState!));

        try
        {
            // 失败/取消不抛异常，完成信号都走事件；事件先于该方法返回的 Task 完成，顺序等待即可
            await downloader.DownloadFileTaskAsync(url, path, ct);
            var (error, package) = await tcs.Task;

            // 成功判定见 IsDownloadSuccess：Completed 即成功；Failed 且目标仍在时按成功处理
            // 目标已存在时库按 FileExistPolicy.IgnoreDownload 直接发 Stopped（DownloadService.ProvideDownloadOnFile），
            // 本层判为未完成，故调用方须先把不可信的残留删掉
            if (IsDownloadSuccess(package.Status, File.Exists(path)))
            {
                return;
            }

            if (package.Status == DownloadStatus.Failed)
            {
                throw error ?? new IOException($"下载失败：{path}");
            }

            ct.ThrowIfCancellationRequested( );
            // 库把传输中的取消（含 HttpClient 超时）报成 Stopped 而不带失败状态：带取消类异常时按远端失败上抛，
            // 交调用方决定是否换地址重试；其余 Stopped 是本地前置条件（目标已存在等），保持原有失败处理
            if (package.Status == DownloadStatus.Stopped && error is OperationCanceledException)
            {
                throw new DownloadTransportException("下载中断（连接超时或被对端关闭）", error);
            }

            throw new IOException("下载未完成");
        }
        finally
        {
            client.Dispose( );
        }
    }

    // 下载成功判定：Completed 即为成功；Failed 且目标文件仍在时按成功处理
    // 目标已存在即跳过不经过这里：库按 FileExistPolicy.IgnoreDownload 发的是 Stopped，本层判为未完成
    // 文件不存在的 Failed 才是真实下载失败。判定抽成纯函数以便单测锁定，库升级若改判会在这里先报错
    internal static bool IsDownloadSuccess(DownloadStatus status, bool fileExists)
    {
        return status == DownloadStatus.Completed
               || (status == DownloadStatus.Failed && fileExists);
    }

    // 下载客户端：请求头与 AddDownloadHeaders 一致（UA / Referer 按平台 / Cookie）
    // 关闭自动解压以免媒体流被当压缩内容处理；TLS 校验可由环境变量关闭
    // 重定向由 DownloadHeaderHandler 手动跟随并校验目标主机：系统自动跟随会把 Cookie 一并送往跳转目标
    private static HttpClient BuildHttpClient(string cookie)
    {
        var handler = new SocketsHttpHandler
        {
            AllowAutoRedirect = false,
            AutomaticDecompression = DecompressionMethods.None,
            ConnectTimeout = TimeSpan.FromSeconds(30),
            SslOptions = { RemoteCertificateValidationCallback = (_, _, _, sslPolicyErrors) => HTTPUtil.IsTlsAcceptable(sslPolicyErrors) },
        };
        return new HttpClient(new DownloadHeaderHandler(handler, cookie)) { Timeout = Timeout.InfiniteTimeSpan };
    }

    // 媒体域名白名单：跳转只在这几个域内跟随，Cookie 也只随这些主机发送
    private static readonly string[] MediaHostSuffixes =
    [
        "bilivideo.com", "bilivideo.cn", "bilibili.com", "akamaized.net", "hdslb.com",
    ];

    internal static bool IsMediaHost(string host)
    {
        foreach (var suffix in MediaHostSuffixes)
        {
            if (host.Equals(suffix, StringComparison.OrdinalIgnoreCase)
                || host.EndsWith("." + suffix, StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }
        }

        return false;
    }
}

// 按请求 URL 平台分支加下载头（与 AddDownloadHeaders 一致）：android 平台地址带 Referer 会被拒
// 跳转在内部逐跳处理：目标不在媒体域名白名单内即拒绝跟随，异常交下载层的宿主替换回退
internal sealed class DownloadHeaderHandler(HttpMessageHandler inner, string cookie) : DelegatingHandler(inner)
{
    private const int MaxRedirects = 5;

    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        var current = request;
        HttpRequestMessage? created = null;
        try
        {
            for (var hop = 0; ; hop++)
            {
                ApplyHeaders(current);
                var response = await base.SendAsync(current, cancellationToken).ConfigureAwait(false);
                var location = response.Headers.Location;
                if (location is null || hop >= MaxRedirects)
                {
                    return response;
                }

                var target = new Uri(current.RequestUri!, location);
                var status = response.StatusCode;
                response.Dispose( );
                if (!DownloaderAdapter.IsMediaHost(target.Host))
                {
                    throw new HttpRequestException($"媒体地址跳转到非 B 站主机（{target.Host}），已拒绝跟随", null, status);
                }

                var next = new HttpRequestMessage(current.Method, target);
                foreach (var header in current.Headers)
                {
                    next.Headers.TryAddWithoutValidation(header.Key, header.Value);
                }

                created?.Dispose( );
                created = next;
                current = next;
            }
        }
        finally
        {
            created?.Dispose( );
        }
    }

    private void ApplyHeaders(HttpRequestMessage request)
    {
        // 缺 UA 的请求会被 B 站 CDN 直接 403 拒绝
        if (!request.Headers.Contains("User-Agent"))
        {
            request.Headers.TryAddWithoutValidation("User-Agent", "Mozilla/5.0");
        }

        if (!request.Headers.Contains("Referer") && !BiliHeaders.IsAndroidPlatformUrl(request.RequestUri!.AbsoluteUri))
        {
            request.Headers.TryAddWithoutValidation("Referer", BiliApi.Site);
        }

        // Cookie 只随 B 站域名发出：跳转已被本类拒绝，这里再有一道自检，防止直接复用该 handler 时外发
        if (cookie.Length != 0 && !request.Headers.Contains("Cookie")
            && DownloaderAdapter.IsMediaHost(request.RequestUri!.Host))
        {
            request.Headers.TryAddWithoutValidation("Cookie", cookie);
        }
    }
}
