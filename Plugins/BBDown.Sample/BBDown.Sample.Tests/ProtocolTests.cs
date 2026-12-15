using System.Text.Json;

using BBDown.Core.Download;
using BBDown.Sample;

namespace BBDown.Sample.Tests;

// 协议约定测试：主程序以 PascalCase 写请求 JSON，示例插件用 SampleJsonContext 反序列化
// BBDown.Core 的 PostProcessRequest，字段名与值必须严格相符（模板的核心约定）
public class ProtocolTests
{
    [Fact]
    public void RequestJson_DeserializesPascalCaseFields( )
    {
        const string json =
            """{"Aid":"170001","Cid":"283298412","Kind":"video","TrackPath":"D:\\Downloads\\video.m4s","DestPath":"D:\\Downloads\\video.m4s.out.mp4","Ffmpeg":"D:\\ffmpeg\\bin\\ffmpeg.exe"}""";

        var request = JsonSerializer.Deserialize(json, SampleJsonContext.Default.PostProcessRequest);

        Assert.NotNull(request);
        Assert.Equal("170001", request!.Aid);
        Assert.Equal("283298412", request.Cid);
        Assert.Equal("video", request.Kind);
        Assert.Equal("D:\\Downloads\\video.m4s", request.TrackPath);
        Assert.Equal("D:\\Downloads\\video.m4s.out.mp4", request.DestPath);
        Assert.Equal("D:\\ffmpeg\\bin\\ffmpeg.exe", request.Ffmpeg);
    }

    [Fact]
    public void RequestJson_SerializesProtocolFieldNames( )
    {
        var request = new PostProcessRequest("1", "2", "audio", "a.m4s", "a.out.mp4", "ffmpeg");

        var json = JsonSerializer.Serialize(request, SampleJsonContext.Default.PostProcessRequest);

        Assert.Equal("""{"Aid":"1","Cid":"2","Kind":"audio","TrackPath":"a.m4s","DestPath":"a.out.mp4","Ffmpeg":"ffmpeg"}""", json);
    }
}
