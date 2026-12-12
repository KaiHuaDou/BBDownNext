using System.Collections.Generic;

using BBDown.Core.Media;

namespace BBDown.Core.Tests;

// x/player/wbi/v2 是章节、充电标记与字幕清单的唯一解析点
public class PlayerV2Tests
{
    [Fact]
    public void Parse_ReadsViewPoints( )
    {
        const string Json = """
        {"code":0,"data":{"view_points":[{"content":"Intro","from":0,"to":10},{"content":"正片","from":10,"to":20}]}}
        """;

        var meta = PlayerV2.Parse(Json);

        Assert.Equal(2, meta.Points.Count);
        Assert.Equal("正片", meta.Points[1].Title);
        Assert.Equal(10, meta.Points[1].Start);
        Assert.Equal(20, meta.Points[1].End);
    }

    // 章节字段非数字或缺失时跳过该章节：整段抛出会吞成 Empty，Empty 的 is_upower_exclusive=false
    // 会让充电试看片段被当成完整视频并写入归档
    [Fact]
    public void Parse_SkipsMalformedPoints_KeepsRest( )
    {
        const string Json = """
        {"code":0,"data":{"is_upower_exclusive":true,"view_points":[{"content":"Intro","from":0,"to":10},{"content":"坏章节","from":"x","to":20},{"content":"缺 to"},{"content":"正片","from":30,"to":40}]}}
        """;

        var meta = PlayerV2.Parse(Json);

        Assert.Equal(2, meta.Points.Count);
        Assert.Equal("Intro", meta.Points[0].Title);
        Assert.Equal("正片", meta.Points[1].Title);
        Assert.Equal(30, meta.Points[1].Start);
        Assert.Equal(40, meta.Points[1].End);
        Assert.True(meta.UpowerExclusive);
    }

    [Fact]
    public void Parse_ReadsUpowerExclusiveAndTitle( )
    {
        const string Json = """
        {"code":0,"data":{"is_upower_exclusive":true,"is_upower_play":false,"elec_high_level":{"privilege_type":3,"title":"该视频为「铁粉」专属视频"}}}
        """;

        var meta = PlayerV2.Parse(Json);

        Assert.True(meta.UpowerExclusive);
        Assert.Equal("该视频为「铁粉」专属视频", meta.UpowerTitle);
    }

    [Fact]
    public void Parse_NormalVideo_ReportsNotExclusive( )
    {
        const string Json = """
        {"code":0,"data":{"is_upower_exclusive":false,"elec_high_level":{"privilege_type":0,"title":""}}}
        """;

        var meta = PlayerV2.Parse(Json);

        Assert.False(meta.UpowerExclusive);
        Assert.Equal("", meta.UpowerTitle);
        Assert.Empty(meta.Points);
    }

    [Fact]
    public void Parse_ErrorResponse_ReturnsEmpty( )
    {
        var meta = PlayerV2.Parse("""{"code":-404,"message":"啥都木有","data":null}""");

        Assert.Empty(meta.Points);
        Assert.False(meta.UpowerExclusive);
        Assert.Equal("", meta.UpowerTitle);
        Assert.Null(meta.Subtitles);
    }

    [Fact]
    public void Parse_ReadsSubtitleList( )
    {
        const string Json = """
        {"code":0,"data":{"subtitle":{"subtitles":[{"lan":"zh-CN","subtitle_url":"https://x/a.json"},{"lan":"en","subtitle_url":"https://x/b.json"}]}}}
        """;

        var subtitles = PlayerV2.Parse(Json).Subtitles;

        Assert.NotNull(subtitles);
        Assert.Equal(2, subtitles!.Count);
        Assert.Equal("zh-CN", subtitles![0].Lan);
        Assert.Equal("https://x/b.json", subtitles![1].Url);
    }

    // 空地址条目（AI 字幕常见）无法下载，不进清单
    [Fact]
    public void Parse_SkipsSubtitleWithoutUrl( )
    {
        const string Json = """
        {"code":0,"data":{"subtitle":{"subtitles":[{"lan":"ai-zh","subtitle_url":""},{"lan":"en","subtitle_url":"https://x/b.json"}]}}}
        """;

        var subtitles = PlayerV2.Parse(Json).Subtitles;

        Assert.NotNull(subtitles);
        var item = Assert.Single(subtitles!);
        Assert.Equal("en", item.Lan);
    }

    // 无字幕节点返回 null（无法判断），空数组返回空列表（接口明确没有字幕）
    [Theory]
    [InlineData("""{"code":0,"data":{}}""", false)]
    [InlineData("""{"code":0,"data":{"subtitle":{"subtitles":[]}}}""", true)]
    public void Parse_AbsentSubtitleNodeIsUnknown_EmptyListIsAuthoritative(string json, bool hasList)
    {
        var subtitles = PlayerV2.Parse(json).Subtitles;

        if (hasList)
        {
            Assert.NotNull(subtitles);
            Assert.Empty(subtitles!);
        }
        else
        {
            Assert.Null(subtitles);
        }
    }
}
