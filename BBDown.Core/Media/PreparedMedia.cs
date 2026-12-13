using BBDown.Core.Entity;

namespace BBDown.Core.Media;

/// <summary>
/// 媒体准备阶段的结果：解析结果与链路最终保存路径
/// </summary>
internal abstract record PreparedMedia(ParsedResult ParsedResult, string SavePath);

/// <summary>
/// DASH 准备结果：已按内容集清轨、排序，并确定所选音视频序号
/// </summary>
internal sealed record PreparedDash(ParsedResult ParsedResult, int VIndex, int AIndex, string SavePath)
    : PreparedMedia(ParsedResult, SavePath);

/// <summary>
/// FLV 准备结果：Clips 已替换 host，OriginalClips 保留替换前的地址供下载失败回退
/// </summary>
internal sealed record PreparedFlv(ParsedResult ParsedResult, string[] OriginalClips, string SavePath)
    : PreparedMedia(ParsedResult, SavePath);
