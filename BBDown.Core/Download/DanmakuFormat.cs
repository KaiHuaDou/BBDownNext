using System;
using System.Collections.Generic;
using System.Linq;

namespace BBDown.Core.Download;

/// <summary>
/// 弹幕输出格式
/// </summary>
public enum DanmakuFormat
{
    /// <summary>
    /// B 站弹幕 XML
    /// </summary>
    Xml,
    /// <summary>
    /// ASS 字幕
    /// </summary>
    Ass,
}

/// <summary>
/// 弹幕格式的默认集合与名称解析
/// </summary>
public static class DanmakuFormatInfo
{
    // 默认
    /// <summary>
    /// 默认同时输出 XML 与 ASS
    /// </summary>
    public static readonly DanmakuFormat[] DefaultFormats = [DanmakuFormat.Xml, DanmakuFormat.Ass];
    // 可选项
    /// <summary>
    /// 可选的格式名集合，值为小写，匹配忽略大小写
    /// </summary>
    public static readonly IReadOnlySet<string> AllFormatNames = new HashSet<string>(
        Enum.GetNames<DanmakuFormat>( ).Select(f => f.ToLowerInvariant( )),
        StringComparer.OrdinalIgnoreCase);

    /// <summary>
    /// 按名称取格式，忽略大小写；未知值按 `xml`
    /// </summary>
    /// <param name="formatName">格式名，忽略大小写</param>
    public static DanmakuFormat FromFormatName(string formatName)
    {
        return formatName.ToLowerInvariant( ) switch
        {
            "xml" => DanmakuFormat.Xml,
            "ass" => DanmakuFormat.Ass,
            _ => DanmakuFormat.Xml,
        };
    }
}
