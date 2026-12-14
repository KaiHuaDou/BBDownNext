#pragma warning disable CA2227 // 排序回写/分 P 拷贝/解析替换需整体替换集合，保留 setter

using System;
using System.Collections.Generic;

using BBDown.Core.Util;

namespace BBDown.Core.Entity;

/// <summary>
/// 分 P 信息：稿件标识、标题、时长与可选轨道
/// </summary>
public class Page
{
    /// <summary>
    /// 分 P 序号，从 1 开始
    /// </summary>
    public required int Index { get; set; }

    // aid/cid 逐字来自 API 响应（对端可控），是工作区目录与文件名模板的组成段
    // setter 经 GetValidFileName 单一收口净化（合法数字恒等；含分隔符 / .. 的值被转义，无法穿越工作目录）
    /// <summary>
    /// 稿件 aid；写入时净化非法文件名字符
    /// </summary>
    public required string Aid
    {
        get;
        set => field = FileNameUtil.GetValidFileName(value);
    } = "";

    /// <summary>
    /// 分 P 的 cid；写入时净化非法文件名字符
    /// </summary>
    public required string Cid
    {
        get;
        set => field = FileNameUtil.GetValidFileName(value);
    } = "";

    /// <summary>
    /// 番剧单集 ep_id；非番剧为空串
    /// </summary>
    public required string EpId { get; set; }
    /// <summary>
    /// 分 P 标题
    /// </summary>
    public required string Title { get; set; }
    /// <summary>
    /// 时长，秒
    /// </summary>
    public required int Dur { get; set; }
    /// <summary>
    /// 分辨率，如 `1920x1080`
    /// </summary>
    public required string Res { get; set; }
    /// <summary>
    /// 发布时间，Unix 秒
    /// </summary>
    public required long PubTime { get; set; }
    /// <summary>
    /// 封面地址
    /// </summary>
    public string? Cover { get; set; }
    /// <summary>
    /// 视频简介
    /// </summary>
    public string? Desc { get; set; }
    /// <summary>
    /// UP 主名称
    /// </summary>
    public string? OwnerName { get; set; }
    /// <summary>
    /// UP 主 mid
    /// </summary>
    public string? OwnerMid { get; set; }
    // 番剧/课程等场景 aid 可能为空或非数字，此时没有对应 BV 号，不应连累文件名模板与元数据写入
    // 超出 BV 编码区间的值（对端可控）同样按「没有 BV 号」处理，而不是让 Encode 抛异常
    /// <summary>
    /// 由 aid 换算的 BV 号；aid 非数字或超出编码区间时为空串
    /// </summary>
    public string Bvid => long.TryParse(Aid, out var avid) && BilibiliBvConverter.CanEncode(avid) ? BilibiliBvConverter.Encode(avid) : "";
    // CA1002: 保持 List<T>，调用方（BBDown 主项目）会对该集合执行 Add/整体替换
    /// <summary>
    /// 分段（看点）列表
    /// </summary>
    public List<ViewPoint> Points { get; set; } = [];

    // 沿用原拷贝构造行为：Desc/Points 不随源 Page 复制
    /// <summary>
    /// 复制该分 P 并替换序号；简介与看点不参与复制
    /// </summary>
    /// <param name="index">新的分 P 序号</param>
    public Page CopyWith(int index)
    {
        return new( )
        {
            Index = index,
            Aid = Aid,
            Cid = Cid,
            EpId = EpId,
            Title = Title,
            Dur = Dur,
            Res = Res,
            PubTime = PubTime,
            Cover = Cover,
            OwnerName = OwnerName,
            OwnerMid = OwnerMid,
        };
    }

    // 等值仅看 Aid/Cid/EpId（跨列表去重用），勿用 record 全成员等值
    /// <summary>
    /// 按 aid、cid 与 ep_id 判等，用于跨列表去重
    /// </summary>
    public override bool Equals(object? obj)
    {
        return obj is Page page &&
               Aid == page.Aid &&
               Cid == page.Cid &&
               EpId == page.EpId;
    }

    /// <summary>
    /// 按 aid、cid 与 ep_id 生成哈希
    /// </summary>
    public override int GetHashCode( )
    {
        return HashCode.Combine(Aid, Cid, EpId);
    }
}

/// <summary>
/// 视频分段（看点）
/// </summary>
public record ViewPoint
{
    /// <summary>
    /// 看点标题
    /// </summary>
    public required string Title { get; init; }
    /// <summary>
    /// 起点，秒
    /// </summary>
    public required int Start { get; init; }
    /// <summary>
    /// 终点，秒
    /// </summary>
    public required int End { get; init; }
}

/// <summary>
/// 一条视频轨
/// </summary>
public class Video
{
    /// <summary>
    /// 流 id
    /// </summary>
    public required string Id { get; set; }
    /// <summary>
    /// 清晰度名称，如 `1080P 高码率`
    /// </summary>
    public required string Dfn { get; set; }
    /// <summary>
    /// 播放地址
    /// </summary>
    public required string BaseUrl { get; set; }
    /// <summary>
    /// 分辨率，如 `1920x1080`
    /// </summary>
    public string? Res { get; set; }
    /// <summary>
    /// 帧率
    /// </summary>
    public string? Fps { get; set; }
    /// <summary>
    /// 编码，如 `HEVC`、`AVC`
    /// </summary>
    public required string Codecs { get; set; }
    /// <summary>
    /// 码率，bps
    /// </summary>
    public long Bandwidth { get; set; }
    /// <summary>
    /// 时长，秒
    /// </summary>
    public int Dur { get; set; }
    /// <summary>
    /// 估算体积，字节
    /// </summary>
    public double Size { get; set; }

    /// <summary>
    /// 按 id、清晰度、分辨率、帧率、编码、码率与时长判等
    /// </summary>
    public override bool Equals(object? obj)
    {
        return obj is Video video &&
               Id == video.Id &&
               Dfn == video.Dfn &&
               Res == video.Res &&
               Fps == video.Fps &&
               Codecs == video.Codecs &&
               Bandwidth == video.Bandwidth &&
               Dur == video.Dur;
    }

    /// <summary>
    /// 按 id、清晰度、分辨率、帧率、编码、码率与时长生成哈希
    /// </summary>
    public override int GetHashCode( )
    {
        return HashCode.Combine(Id, Dfn, Res, Fps, Codecs, Bandwidth, Dur);
    }
}

/// <summary>
/// 一条音频轨
/// </summary>
public class Audio
{
    /// <summary>
    /// 流 id
    /// </summary>
    public required string Id { get; set; }
    /// <summary>
    /// 音质名称
    /// </summary>
    public required string Dfn { get; set; }
    /// <summary>
    /// 播放地址
    /// </summary>
    public required string BaseUrl { get; set; }
    /// <summary>
    /// 编码，如 `M4A`、`E-AC-3`
    /// </summary>
    public required string Codecs { get; set; }
    /// <summary>
    /// 码率，bps
    /// </summary>
    public required long Bandwidth { get; set; }
    /// <summary>
    /// 时长，秒
    /// </summary>
    public required int Dur { get; set; }

    // E-AC-3 => EAC3；按不变文化转大写，避免 'i' 在 tr-TR 等区域下变成 'İ' 而与优先级键对不上
    /// <summary>
    /// 去掉连字符并转大写的编码，用于与优先级键比较
    /// </summary>
    public string ShortCodecs => Codecs.ToUpperInvariant( ).Replace("-", string.Empty);

    /// <summary>
    /// 按 id、音质、编码、码率与时长判等
    /// </summary>
    public override bool Equals(object? obj)
    {
        return obj is Audio audio &&
               Id == audio.Id &&
               Dfn == audio.Dfn &&
               Codecs == audio.Codecs &&
               Bandwidth == audio.Bandwidth &&
               Dur == audio.Dur;
    }

    /// <summary>
    /// 按 id、音质、编码、码率与时长生成哈希
    /// </summary>
    public override int GetHashCode( )
    {
        return HashCode.Combine(Id, Dfn, Codecs, Bandwidth, Dur);
    }
}

/// <summary>
/// 一条字幕
/// </summary>
public record Subtitle
{
    /// <summary>
    /// 语言代码，如 `zh-CN`
    /// </summary>
    public required string Lan { get; set; }
    /// <summary>
    /// 字幕地址
    /// </summary>
    public required string Url { get; set; }
    /// <summary>
    /// 本地路径；未下载时为空
    /// </summary>
    public required string Path { get; set; }
}

/// <summary>
/// FLV 分段
/// </summary>
public record Clip
{
    /// <summary>
    /// 分段序号，从 0 开始
    /// </summary>
    public required int Index { get; init; }
    /// <summary>
    /// 起点，毫秒
    /// </summary>
    public required long From { get; init; }
    /// <summary>
    /// 终点，毫秒
    /// </summary>
    public required long To { get; init; }
}

/// <summary>
/// 待混入的附加音轨：背景音与配音
/// </summary>
public record AudioMaterial
{
    /// <summary>
    /// 音轨名
    /// </summary>
    public required string Title { get; init; }
    /// <summary>
    /// 演职员；无则为空串
    /// </summary>
    public required string PersonName { get; init; }
    /// <summary>
    /// 音轨文件路径
    /// </summary>
    public required string Path { get; init; }
}

/// <summary>
/// 一组配音轨：同一条配音的多条候选
/// </summary>
public record AudioMaterialInfo
{
    /// <summary>
    /// 配音名；接口未给出时取音频 id
    /// </summary>
    public required string Title { get; set; }
    /// <summary>
    /// 演职员；接口未给出时取版本名
    /// </summary>
    public required string PersonName { get; set; }
    /// <summary>
    /// 相对工作目录的轨道路径
    /// </summary>
    public required string Path { get; set; }
    // CA1002: 保持 List<T>，调用方（BBDown 主项目）会整体替换该集合（排序后回写）
    /// <summary>
    /// 该配音的音频轨候选
    /// </summary>
    public required List<Audio> Audio { get; set; }
}
