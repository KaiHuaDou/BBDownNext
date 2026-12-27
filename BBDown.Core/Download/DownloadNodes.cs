using System;
using System.Collections.Generic;
using System.Linq;

namespace BBDown.Core.Download;

/// <summary>
/// 下载服务器选择结果。<see cref="Mode"/> 为 <see cref="Keep"/>、<see cref="KeepPcdn"/> 或 <see cref="Custom"/>
/// </summary>
public readonly record struct UposChoice(string Mode, string Host = "")
{
    /// <summary>
    /// 保留接口下发的地址
    /// </summary>
    public const string Keep = "[keep]";
    /// <summary>
    /// 保留带端口的 PCDN 地址
    /// </summary>
    public const string KeepPcdn = "[keep-pcdn]";
    /// <summary>
    /// 替换到 <see cref="Host"/> 指定的服务器
    /// </summary>
    public const string Custom = "custom";
}

/// <summary>
/// 内置下载节点
/// </summary>
public sealed record DownloadNode(string Id, string Host, string Provider)
{
    /// <summary>
    /// 下拉列表显示名
    /// </summary>
    public string DisplayName => $"[{Id}] · {Provider}";
}

/// <summary>
/// 内置下载节点与 --upos-host 取值解析
/// </summary>
public static class DownloadNodes
{
    /// <summary>
    /// 默认节点名
    /// </summary>
    public const string DefaultNodeId = "coso1";

    /// <summary>
    /// 默认下载服务器选择，等价于 <see cref="DefaultHost"/>
    /// </summary>
    public const string Default = $"[{DefaultNodeId}]";

    /// <summary>
    /// 默认备用服务器
    /// </summary>
    public const string DefaultHost = "upos-sz-mirrorcoso1.bilivideo.com";

    /// <summary>
    /// 全部内置节点
    /// </summary>
    public static IReadOnlyList<DownloadNode> All { get; } =
    [
        new("ali", "upos-sz-mirrorali.bilivideo.com", "阿里云"),
        new("alib", "upos-sz-mirroralib.bilivideo.com", "阿里云"),
        new("alio1", "upos-sz-mirroralio1.bilivideo.com", "阿里云"),
        new("cos", "upos-sz-mirrorcos.bilivideo.com", "腾讯云"),
        new("cosb", "upos-sz-mirrorcosb.bilivideo.com", "腾讯云"),
        new("coso1", DefaultHost, "腾讯云"),
        new("tf_tx", "upos-tf-all-tx.bilivideo.com", "腾讯云"),
        new("hw", "upos-sz-mirrorhw.bilivideo.com", "华为云"),
        new("hwb", "upos-sz-mirrorhwb.bilivideo.com", "华为云"),
        new("hwo1", "upos-sz-mirrorhwo1.bilivideo.com", "华为云"),
        new("08c", "upos-sz-mirror08c.bilivideo.com", "华为云"),
        new("08h", "upos-sz-mirror08h.bilivideo.com", "华为云"),
        new("08ct", "upos-sz-mirror08ct.bilivideo.com", "华为云"),
        new("tf_hw", "upos-tf-all-hw.bilivideo.com", "华为云"),
        new("aliov", "upos-sz-mirroraliov.bilivideo.com", "阿里云海外"),
        new("cosov", "upos-sz-mirrorcosov.bilivideo.com", "腾讯云海外"),
        new("akamai", "upos-hz-mirrorakam.akamaized.net", "Akamai 海外"),
    ];

    /// <summary>
    /// 按节点名查找服务器地址，未命中返回 null
    /// </summary>
    public static string? FindHost(string name)
    {
        return All.FirstOrDefault(node => node.Id.Equals(name, StringComparison.OrdinalIgnoreCase))?.Host;
    }

    /// <summary>
    /// 解析 --upos-host 取值；非法时返回 default 并给出错误说明
    /// </summary>
    public static UposChoice Parse(string? value, out string? error)
    {
        error = null;
        var text = value?.Trim( ) ?? "";
        if (text.Length == 0)
        {
            return new(UposChoice.Custom, DefaultHost);
        }

        if (text.Equals(UposChoice.Keep, StringComparison.OrdinalIgnoreCase))
        {
            return new(UposChoice.Keep);
        }

        if (text.Equals(UposChoice.KeepPcdn, StringComparison.OrdinalIgnoreCase))
        {
            return new(UposChoice.KeepPcdn);
        }

        if (text.StartsWith('[') && text.EndsWith(']'))
        {
            var name = text[1..^1].Trim( );
            if (FindHost(name) is { } host)
            {
                return new(UposChoice.Custom, host);
            }

            error = $"未知下载节点：{text}；可选节点：{string.Join("、", All.Select(node => node.Id))}";
            return default;
        }

        if (FindHost(text) is not null)
        {
            error = $"内置节点名需写成 [{text}]";
            return default;
        }

        if (!IsValidHost(text))
        {
            error = $"下载服务器地址无效：{text}";
            return default;
        }

        return new(UposChoice.Custom, text);
    }

    // 裸值只接受 authority（host 或 host:port），不允许协议、路径、查询、片段与正则替换符
    private static bool IsValidHost(string text)
    {
        return !text.Contains('$')
            && Uri.TryCreate($"http://{text}/", UriKind.Absolute, out var uri)
            && uri.Host.Length > 0
            && uri.UserInfo.Length == 0
            && uri.PathAndQuery == "/"
            && uri.Fragment.Length == 0;
    }
}
