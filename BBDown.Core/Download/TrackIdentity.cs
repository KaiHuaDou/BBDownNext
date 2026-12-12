using BBDown.Core.Entity;

namespace BBDown.Core.Download;

/// <summary>
/// 轨文件对应的选择标识：写进同名旁车文件
/// 换画质或换音轨后，同路径上的旧文件凭该标识识别成另一份内容，不会被当作成品复用
/// </summary>
public readonly record struct TrackIdentity(string Tag)
{
    public static TrackIdentity Video(Video video)
    {
        return new TrackIdentity($"v|{video.Id}|{video.Dfn}|{video.Codecs}|{video.Res}");
    }

    public static TrackIdentity Audio(Audio audio)
    {
        return new TrackIdentity($"a|{audio.Id}|{audio.Dfn}|{audio.Codecs}");
    }

    public static TrackIdentity Flv(Video? video)
    {
        return new TrackIdentity(video is null ? "flv" : $"flv|{video.Dfn}|{video.Codecs}");
    }

    public TrackIdentity WithClip(int index)
    {
        return new TrackIdentity($"{Tag}|{index}");
    }

    public override string ToString( )
    {
        return Tag;
    }
}
