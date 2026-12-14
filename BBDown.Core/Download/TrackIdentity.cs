using BBDown.Core.Entity;

namespace BBDown.Core.Download;

/// <summary>
/// 轨文件对应的选择标识：写进同名旁车文件
/// 换画质或换音轨后，同路径上的旧文件凭该标识识别成另一份内容，不会被当作成品复用
/// </summary>
public readonly record struct TrackIdentity(string Tag)
{
    /// <summary>
    /// 视频轨标识，含流 id、清晰度、编码与分辨率
    /// </summary>
    /// <param name="video">选中的视频轨</param>
    public static TrackIdentity Video(Video video)
    {
        return new TrackIdentity($"v|{video.Id}|{video.Dfn}|{video.Codecs}|{video.Res}");
    }

    /// <summary>
    /// 音频轨标识，含流 id、清晰度与编码
    /// </summary>
    /// <param name="audio">选中的音频轨</param>
    public static TrackIdentity Audio(Audio audio)
    {
        return new TrackIdentity($"a|{audio.Id}|{audio.Dfn}|{audio.Codecs}");
    }

    /// <summary>
    /// FLV 轨标识；无视频轨时取常量 `flv`
    /// </summary>
    /// <param name="video">FLV 的视频流，可能为空</param>
    public static TrackIdentity Flv(Video? video)
    {
        return new TrackIdentity(video is null ? "flv" : $"flv|{video.Dfn}|{video.Codecs}");
    }

    /// <summary>
    /// 在标识后追加分段序号
    /// </summary>
    /// <param name="index">分段序号，从 0 开始</param>
    public TrackIdentity WithClip(int index)
    {
        return new TrackIdentity($"{Tag}|{index}");
    }

    /// <summary>
    /// 返回写入旁车文件的标识串
    /// </summary>
    public override string ToString( )
    {
        return Tag;
    }
}
