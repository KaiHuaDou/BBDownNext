using System;
using System.Linq;

namespace BBDown.Core.Download;

/// <summary>
/// 评论导出格式
/// </summary>
public enum CommentFormat
{
    /// <summary>
    /// 结构化 JSON
    /// </summary>
    Json,
    /// <summary>
    /// 纯文本
    /// </summary>
    Txt,
}

/// <summary>
/// 评论格式的默认集合与名称解析
/// </summary>
public static class CommentFormatInfo
{
    // 默认
    /// <summary>
    /// 默认同时导出 JSON 与纯文本
    /// </summary>
    public static readonly CommentFormat[] DefaultFormats = [CommentFormat.Json, CommentFormat.Txt];
    // 可选项
    /// <summary>
    /// 可选的格式名（小写）
    /// </summary>
    public static readonly string[] AllFormatNames =
        [.. Enum.GetNames<CommentFormat>( ).Select(f => f.ToLower( ))];

    /// <summary>
    /// 按小写名取格式；未知值按 `json`
    /// </summary>
    /// <param name="formatName">格式名，忽略大小写</param>
    public static CommentFormat FromFormatName(string formatName)
    {
        return formatName switch
        {
            "json" => CommentFormat.Json,
            "txt" => CommentFormat.Txt,
            _ => CommentFormat.Json,
        };
    }
}
