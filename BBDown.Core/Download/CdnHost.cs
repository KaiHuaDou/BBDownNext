using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;

using BBDown.Core.Entity;

using static BBDown.Core.Logger;
using static BBDown.Core.Util.Utils;

namespace BBDown.Core.Download;

internal static partial class CdnHost
{
    /// <summary>
    /// 按优先级处理下载域名替换
    /// 1. [keep] 保留原地址
    /// 2. [keep-pcdn] 保留带端口的 PCDN 地址，其余替换为默认备用节点
    /// 3. 默认 [coso1]、内置节点与裸地址无条件替换
    /// </summary>
    internal static void Apply(DownloadRequest myOption, Video? selectedVideo, Audio? selectedAudio)
    {
        selectedVideo?.BaseUrl = ApplyCdnHostPolicy(selectedVideo.BaseUrl, myOption, "视频流");
        selectedAudio?.BaseUrl = ApplyCdnHostPolicy(selectedAudio.BaseUrl, myOption, "音频流");
    }

    // FLV 走分段直链，同样按 upos-host 策略换域名
    internal static void Apply(DownloadRequest myOption, List<string> clips)
    {
        ArgumentNullException.ThrowIfNull(clips);
        for (var i = 0; i < clips.Count; i++)
        {
            clips[i] = ApplyCdnHostPolicy(clips[i], myOption, i == 0 ? "FLV 分段" : null);
        }
    }

    /// <summary>
    /// 按优先级替换下载域名。<paramref name="label"/> 为 null 时静默处理（批量分段只提示一次）
    /// </summary>
    private static string ApplyCdnHostPolicy(string url, DownloadRequest myOption, string? label)
    {
        var choice = DownloadNodes.Parse(myOption.UposHost, out _);
        if (choice.Mode == UposChoice.Keep)
        {
            return url;
        }

        if (choice.Mode == UposChoice.Custom)
        {
            return Replace(UposRegex( ), choice.Host, "强制替换为用户指定服务器");
        }

        return !PcdnRegex( ).IsMatch(url)
            ? Replace(UposRegex( ), DownloadNodes.DefaultHost, "默认强制替换")
            : url;

        string Replace(Regex pattern, string host, string reason)
        {
            if (!pattern.IsMatch(url))
            {
                return url;
            }

            if (label is not null)
            {
                LogWarn($"{label}：{reason}为 {host}……");
            }

            return pattern.Replace(url, _ => $"://{host}/", 1);
        }
    }

    [GeneratedRegex("://[^/]+/")]
    private static partial Regex UposRegex( );
}
