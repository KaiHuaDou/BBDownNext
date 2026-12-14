using BBDown.Core.Download;

namespace BBDown.Core.Media;

/// <summary>
/// 单分 P 的阶段判据：由内容集与 --info-only 推导
/// 属性全部为派生值，不复制内容位，避免与内容集形成第二个真相来源
/// </summary>
internal readonly record struct PagePlan(DownloadContent Content, bool OnlyShowInfo)
{
    // 是否实际写出产物：--info-only 只解析
    public bool Output => !OnlyShowInfo;

    // 是否产出音视频成品
    public bool Media => Output && Content.HasAny(DownloadContent.Audio | DownloadContent.Video);

    // 是否请求播放地址：--info-only 按定义需要解析，故与 Media 不同
    public bool Resolve => OnlyShowInfo || Content.HasAny(DownloadContent.Audio | DownloadContent.Video);

    // 是否请求 x/player/wbi/v2：媒体链路要章节与试看标记，附属产物只有字幕需要清单
    public bool Player => Resolve || Subtitles;

    // 是否存在需要写出的附属产物
    public bool Assets => Subtitles || Danmaku || Cover;

    public bool Subtitles => Output && Content.HasAny(DownloadContent.Subtitle | DownloadContent.AiSubtitle);

    public bool Danmaku => Output && Content.HasAny(DownloadContent.Danmaku | DownloadContent.DanmakuFull);

    // 弹幕来源为分段接口；ContentSelector 已保证 d 与 D 同时存在时只剩 D
    public bool FullDanmaku => Danmaku && Content.Has(DownloadContent.DanmakuFull);

    public bool Cover => Output && Content.Has(DownloadContent.Cover);

    public bool MuxCover => Media && Content.Has(DownloadContent.MuxCover);
}
