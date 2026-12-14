#pragma warning disable CA2227 // 排序回写/分 P 拷贝/解析替换需整体替换集合，保留 setter

using System.Collections.Generic;

namespace BBDown.Core.Entity;

/// <summary>
/// 一次 playurl 解析的结果：轨道、分段、时长与配音
/// </summary>
public class ParsedResult
{
    /// <summary>
    /// 原始响应文本，仅用于调试转储
    /// </summary>
    public string RawResponse { get; set; } = "";
    /// <summary>
    /// 可选视频轨
    /// </summary>
    public List<Video> VideoTracks { get; set; } = [];
    /// <summary>
    /// 可选音频轨
    /// </summary>
    public List<Audio> AudioTracks { get; set; } = [];
    /// <summary>
    /// 背景音轨候选
    /// </summary>
    public List<Audio> BackgroundAudioTracks { get; set; } = [];
    /// <summary>
    /// 配音轨分组
    /// </summary>
    public List<AudioMaterialInfo> RoleAudioList { get; } = [];
    /// <summary>
    /// 分段（看点）
    /// </summary>
    public List<ViewPoint> ExtraPoints { get; set; } = [];
    /// <summary>playurl 声明的时长（秒），0 表示接口未给出。用于识别充电专属试看片段。</summary>
    public int Duration { get; set; }
    // ⬇⬇⬇⬇⬇ FOR FLV ⬇⬇⬇⬇⬇
    /// <summary>
    /// FLV 分段地址
    /// </summary>
    public List<string> Clips { get; } = [];
    /// <summary>
    /// FLV 可选清晰度
    /// </summary>
    public List<string> Dfns { get; } = [];
}
