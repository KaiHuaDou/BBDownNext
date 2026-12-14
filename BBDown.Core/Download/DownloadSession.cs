using System.Collections.Generic;

using BBDown.Core.Entity;

namespace BBDown.Core.Download;

/// <summary>
/// 单个分 P 下载期间恒定的入参集合，DASH 与 FLV 两条分支共用
/// 随分支推进而变化的 ParsedResult 与 selected 不放进来，仍单独传递
/// </summary>
internal sealed record DownloadSession(
    DownloadRequest Options,
    WorkContext Ctx,
    PageContext PageCtx,
    List<Subtitle> Subtitles,
    DownloadConfig Config,
    PipelineSink Sink)
{
    /// <summary>
    /// 本分 P 的 x/player/wbi/v2 字幕清单；null 表示未取到（改走其它字幕接口），空列表表示接口明确没有字幕
    /// </summary>
    public List<PlayerSubtitleRef>? PlayerSubtitles { get; init; }
}
