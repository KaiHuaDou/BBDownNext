using System;
using System.IO;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;

using BBDown.Core.Util;

using static BBDown.Core.Logger;
using static BBDown.Core.Util.Utils;

namespace BBDown.Core.Download;

internal static class DownloadUtil
{
    // CMCC 的 CDN 节点不支持 Range/多线程分片，强行并发会整体失败，故对其强制单线程
    private const string CmccCdnMarker = "-cmcc-";

    // 旁车文件后缀：记录该轨文件对应的选择，用于识别同名旧轨是否属于本次选择
    private const string IdentitySuffix = ".track";

    // 目标文件与 aria2c 控制文件的四种组合：只有成品可跳过，其余都要重新下载或交给 aria2c 续传
    internal enum TrackState
    {
        Missing,
        Complete,
        AriaStale,
        AriaPartial,
    }

    /// <summary>
    /// 按成品与 aria2c 控制文件是否存在判定落盘情况。两者同时存在时成品不可信：
    /// 控制文件说明上一次下载没走完，成品可能只是 aria2c 预分配的空壳
    /// </summary>
    internal static TrackState ReadState(bool finalExists, bool controlExists)
    {
        return (finalExists, controlExists) switch
        {
            (true, true) => TrackState.AriaStale,
            (true, false) => TrackState.Complete,
            (false, true) => TrackState.AriaPartial,
            _ => TrackState.Missing,
        };
    }

    /// <summary>封面、弹幕这类一次性小文件：下完即走，不保留续传状态。</summary>
    public static async Task DownloadFileAsync(string url, string path, DownloadConfig config, CancellationToken ct = default)
    {
        await DownloadAsync(url, path, config, resumable: false, ct: ct);
    }

    /// <summary>
    /// 唯一的下载入口。数据经 downloader 落到 &lt;path&gt;.download，完成后自动改名为正式文件
    /// 失败或取消时 .download 保留（内嵌续传元数据），下次重跑接着下
    /// <paramref name="fallbackUrl"/> 为 host 替换前的原始直链：替换后的服务器下载失败时改回该地址重试一次
    /// <paramref name="identity"/> 为本次选择的轨道标识，写入旁车文件；与旧旁车不一致时丢弃旧文件重下
    /// </summary>
    public static async Task DownloadAsync(string url, string path, DownloadConfig config, string? fallbackUrl = null, bool resumable = true, TrackIdentity? identity = null, CancellationToken ct = default)
    {
        if (string.IsNullOrEmpty(url))
        {
            return;
        }

        if (!config.NoForceHttp)
        {
            url = ReplaceUrl(url);
        }

        DiscardSelectionMismatch(path, identity);

        try
        {
            await DownloadCoreAsync(url, path, config, resumable, identity, ct);
        }
        catch (Exception ex) when (ShouldFallbackToOriginalHost(url, fallbackUrl, config, ex, ct))
        {
            var original = config.NoForceHttp ? fallbackUrl! : ReplaceUrl(fallbackUrl!);
            LogWarn($"替换后的下载地址失败（{DescribeFailure(ex)}），改用原始地址重新下载……");
            // 已替换地址可能留下半截文件；续传元数据也按旧地址写入，一并丢弃后从原始地址重新开始
            SafeDelete(path);
            DeleteResumeArtifacts(path);
            await DownloadCoreAsync(original, path, config, resumable, identity, ct);
        }
    }

    private static async Task DownloadCoreAsync(string url, string path, DownloadConfig config, bool resumable, TrackIdentity? identity, CancellationToken ct)
    {
        LogDebug("Start downloading: {0}", url);

        var destDir = Path.GetDirectoryName(path)!;
        if (!string.IsNullOrEmpty(destDir) && !Directory.Exists(destDir))
        {
            Directory.CreateDirectory(destDir);
        }

        var singleThread = config.SingleThread;
        if (!singleThread && url.Contains(CmccCdnMarker))
        {
            LogWarn("检测到 CMCC 域名 CDN，已经禁用多线程。");
            singleThread = true;
        }

        var target = new FileInfo(path);
        var state = ReadState(target.Exists, File.Exists(path + ".aria2"));
        // 空文件不算成品：下载器遇到已存在的目标只跳过不覆盖，必须先删掉再下
        if (state == TrackState.Complete && target.Length == 0)
        {
            SafeDelete(path);
            state = TrackState.Missing;
        }

        if (config.UseAria2c)
        {
            // aria2c 中断后目标文件（预分配 / 半成品）与 .aria2 控制文件并存
            // 控制文件仍在时交给 aria2c --continue 恢复，不能把残缺文件当成品跳过
            if (state == TrackState.Complete)
            {
                LogDebug("文件已下载过，跳过下载");
                DeleteResumeArtifacts(path);
                return;
            }

            await BBDownAria2c.RunAsync(config.Aria2cPath ?? "aria2c", BBDownAria2c.BuildArgs(url, path, config.Aria2cArgs, config.Cookie, singleThread, config.ParallelCount), ct);
            // 退出码为 0 但产物不落地：按残留信号区分「未下完」与「未产出」，便于定位
            if (File.Exists(path + ".aria2"))
            {
                throw new InvalidOperationException("aria2c 退出码为 0 但控制文件仍在，下载未完成");
            }

            if (!File.Exists(path))
            {
                throw new InvalidOperationException("aria2c 退出码为 0 但目标文件未产出");
            }

            WriteIdentity(path, identity);
            return;
        }

        // 目标文件已完整产出过：直接跳过（.download 只在中断时残留，此时最终文件不存在）
        if (state == TrackState.Complete)
        {
            LogDebug("文件已下载过，跳过下载");
            DeleteResumeArtifacts(path);
            return;
        }

        if (state == TrackState.AriaStale)
        {
            LogWarn("目标文件存在但 .aria2 控制文件仍在，可能为未完成的下载，重新下载覆盖");
            // 成品与控制文件都要删：下载器遇到已存在的目标只跳过不覆盖，留着会以「下载未完成」失败
            SafeDelete(path);
            SafeDelete(path + ".aria2");
        }

        // AriaPartial 只有控制文件、没有成品：普通下载照常写入，残留的控制文件不影响结果
        await DownloaderAdapter.RunAsync(url, path, config, singleThread, resumable, ct);
        WriteIdentity(path, identity);
    }

    // 删除目标文件及其 downloader 临时文件（混流成功等场景的清理）
    internal static void Discard(string path)
    {
        SafeDelete(path);
        SafeDelete(path + ".download");
        SafeDelete(path + IdentitySuffix);
    }

    // 成品已完整时，其他下载模式在同目标名下遗留的续传文件不再有用，跳过路径顺带回收
    // 遗留的 .download 会让临时目录因非空永不回收；成品不完整时不得调用（续传文件仍有价值）
    internal static void DeleteResumeArtifacts(string path)
    {
        SafeDelete(path + ".download");
        SafeDelete(path + ".aria2");
    }

    // 轨文件名不含选择标识，换画质或换音轨后旧文件会被「长度非 0 即成品」误判复用。
    // 下载成功时把本次选择写进旁车，读到不同选择就整组丢弃
    private static void DiscardSelectionMismatch(string path, TrackIdentity? identity)
    {
        if (identity is not { Tag.Length: > 0 })
        {
            return;
        }

        var selected = identity.Value.Tag;
        var marker = path + IdentitySuffix;
        if (!File.Exists(marker))
        {
            // 无标识的旧文件无法确认属于本次选择：有内容就丢弃，宁可多下一次也不混出旧轨
            if (File.Exists(path))
            {
                LogWarn("已存在的轨文件没有选择标识，重新下载");
                SafeDelete(path);
                DeleteResumeArtifacts(path);
            }

            return;
        }

        string recorded;
        try
        {
            recorded = File.ReadAllText(marker).Trim( );
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            LogDebug("读取轨文件标识失败：{0}", ex.Message);
            return;
        }

        if (recorded.Length == 0 || string.Equals(recorded, selected, StringComparison.Ordinal))
        {
            return;
        }

        LogWarn("已存在的轨文件与当前选择不符，重新下载");
        SafeDelete(path);
        DeleteResumeArtifacts(path);
        SafeDelete(marker);
    }

    // 标识写失败不影响已下载的产物，只少一层陈旧轨识别
    private static void WriteIdentity(string path, TrackIdentity? identity)
    {
        if (identity is not { Tag.Length: > 0 } || !File.Exists(path))
        {
            return;
        }

        try
        {
            File.WriteAllText(path + IdentitySuffix, identity.Value.Tag);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            LogDebug("写入轨文件标识失败：{0}", ex.Message);
        }
    }

    /// <summary>
    /// 远端失败才换地址重试：本地 IO 失败（磁盘满等）与用户取消换地址无济于事
    /// </summary>
    internal static bool IsRemoteFailure(Exception ex)
    {
        return ex is HttpRequestException or TaskCanceledException or DownloadTransportException;
    }

    // 回退条件：地址确经替换（前后主机不同），且失败属于该服务器不行。
    // 备用镜像覆盖不全（旧稿件与大会员影片整片 404）、跳转到不受信任的 PCDN 主机、镜像下线或超时都会走到这里
    private static bool ShouldFallbackToOriginalHost(string url, string? fallbackUrl, DownloadConfig config, Exception ex, CancellationToken ct)
    {
        if (ct.IsCancellationRequested || string.IsNullOrEmpty(fallbackUrl) || !IsRemoteFailure(ex))
        {
            return false;
        }

        var original = config.NoForceHttp ? fallbackUrl : ReplaceUrl(fallbackUrl);
        var host = HostOf(url);
        var originalHost = HostOf(original);
        return host.Length != 0 && originalHost.Length != 0
            && !string.Equals(host, originalHost, StringComparison.OrdinalIgnoreCase);
    }

    // 日志用失败描述：有 HTTP 状态码时给数字码，否则给异常类型
    private static string DescribeFailure(Exception ex)
    {
        return ex is HttpRequestException { StatusCode: { } status } ? ((int) status).ToString( ) : ex.GetType( ).Name;
    }

    private static string HostOf(string url)
    {
        return Uri.TryCreate(url, UriKind.Absolute, out var uri) ? uri.Host : "";
    }

    /// <summary>
    /// 将下载地址强制转换为 HTTP
    /// </summary>
    private static string ReplaceUrl(string url)
    {
        if (url.Contains(".mcdn.bilivideo.cn:"))
        {
            LogDebug("对 [*.mcdn.bilivideo.cn:xxx] 域名不做处理");
            return url;
        }

        // 只换 scheme：带签名参数的 CDN 地址其 query 内可能嵌套 https://，全文替换会破坏签名
        if (!url.StartsWith("https:", StringComparison.OrdinalIgnoreCase))
        {
            return url;
        }

        LogDebug("将 https 更改为 http");
        return $"http:{url["https:".Length..]}";
    }
}
