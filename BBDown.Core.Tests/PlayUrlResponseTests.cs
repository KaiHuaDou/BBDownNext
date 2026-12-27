using System;
using System.Text.Json;

using BBDown.Core.PlayUrl;

namespace BBDown.Core.Tests;

/// <summary>
/// 试看判定（is_preview）的纯函数测试：数字 / 布尔 / 缺失各形态
/// </summary>
public class PlayUrlResponseTests
{
    [Theory]
    [InlineData("""{"is_preview":1}""", true)]
    [InlineData("""{"is_preview":0}""", false)]
    [InlineData("""{"is_preview":true}""", true)]
    [InlineData("""{"is_preview":false}""", false)]
    [InlineData("""{"is_preview":"1"}""", true)]
    [InlineData("""{}""", false)]
    [InlineData("""{"is_preview":null}""", false)]
    public void IsPreview_MatchesPayloadFlag(string json, bool expected)
    {
        using var doc = JsonDocument.Parse(json);
        Assert.Equal(expected, PlayUrlResponse.IsPreview(doc.RootElement));
    }

    [Fact]
    public void IsPreview_NonObjectPayload_ReturnsFalse( )
    {
        using var doc = JsonDocument.Parse("""["is_preview"]""");
        Assert.False(PlayUrlResponse.IsPreview(doc.RootElement));
    }

    // TV UGC 响应为竖屏且全部视频轨不超过 480P 时才带 is_proj=1 重取
    [Theory]
    [InlineData("""{"data":{"dash":{"video":[{"id":32,"width":480,"height":852}]}}}""", true)]
    [InlineData("""{"data":{"dash":{"video":[{"id":32,"width":480,"height":852},{"id":64,"width":720,"height":1280}]}}}""", false)]
    [InlineData("""{"data":{"dash":{"video":[{"id":64,"width":1272,"height":720}]}}}""", false)]
    [InlineData("""{"data":{"dash":{"video":[{"id":32,"width":848,"height":480}]}}}""", false)]
    [InlineData("""{"data":{"durl":[]}}""", false)]
    [InlineData("""{"data":{"dash":{"video":[]}}}""", false)]
    [InlineData("not json", false)]
    public void NeedsTvProjection_MatchesPortraitCapped480PResponse(string json, bool expected)
    {
        Assert.Equal(expected, PlayUrlResponse.NeedsTvProjection(json));
    }

    // 整片可播或范围取值未知都不拦：正常响应不能因字段演进被判成受限
    [Theory]
    [InlineData("""{"result":{"play_check":{"play_detail":"PLAY_WHOLE"}}}""")]
    [InlineData("""{"result":{"play_check":{"play_detail":"PLAY_ALL"}}}""")]
    [InlineData("""{"result":{"play_video_type":"play_whole"}}""")]
    [InlineData("""{"result":{"play_check":{"play_detail":"PLAY_ELSEWHERE"}}}""")]
    [InlineData("""{"result":"suee"}""")]
    [InlineData("""{"result":{"play_check":{"limit_play_reason":""},"dash":{}}}""")]
    public void ThrowIfPlayRestricted_PlayableShapes_DoNotThrow(string json)
    {
        using var doc = JsonDocument.Parse(json);
        PlayUrlResponse.ThrowIfPlayRestricted(doc.RootElement);
    }

    // 仅试看：提示登录与大会员，不能落到笼统的限制文案
    [Fact]
    public void ThrowIfPlayRestricted_Preview_ExplainsLogin( )
    {
        using var doc = JsonDocument.Parse("""{"result":{"play_check":{"play_detail":"PLAY_PREVIEW"}}}""");

        var ex = Assert.Throws<PreviewOnlyException>(( ) => PlayUrlResponse.ThrowIfPlayRestricted(doc.RootElement));

        Assert.Contains("仅提供试看片段", ex.Message);
        Assert.Contains("大会员", ex.Message);
    }

    // 完全不可播：区分登录 / 会员 / 下架 / 地区限制
    [Fact]
    public void ThrowIfPlayRestricted_None_ListsPossibleCauses( )
    {
        using var doc = JsonDocument.Parse("""{"data":{"play_check":{"play_detail":"PLAY_NONE"}}}""");

        var ex = Assert.Throws<PlayRestrictedException>(( ) => PlayUrlResponse.ThrowIfPlayRestricted(doc.RootElement));

        Assert.Contains("完全不可播放", ex.Message);
        Assert.Contains("地区限制", ex.Message);
    }

    // 明确原因优先于范围，文案按原因分流
    [Theory]
    [InlineData("AREA_LIMIT", "区域限制")]
    [InlineData("VIP_LIMIT", "大会员")]
    [InlineData("TIME_LOCK", "尚未到可播放时间")]
    public void ThrowIfPlayRestricted_ReasonWins(string reason, string expected)
    {
        var json = """{"result":{"play_check":{"limit_play_reason":"REASON","play_detail":"PLAY_WHOLE"}}}""".Replace("REASON", reason);
        using var doc = JsonDocument.Parse(json);

        var ex = Assert.Throws<PlayRestrictedException>(( ) => PlayUrlResponse.ThrowIfPlayRestricted(doc.RootElement));

        Assert.Contains(expected, ex.Message);
    }

    // data.result.video_info 这类多层节点同样能读到
    [Fact]
    public void ThrowIfPlayRestricted_ReadsNestedPayload( )
    {
        using var doc = JsonDocument.Parse("""{"data":{"result":{"video_info":{"play_check":{"play_detail":"PLAY_NONE"}}}}}""");

        Assert.Throws<PlayRestrictedException>(( ) => PlayUrlResponse.ThrowIfPlayRestricted(doc.RootElement));
    }

    // 数据节点在 result.video_info 下（v2 接口）同样能读到
    [Fact]
    public void ThrowIfPlayRestricted_ReadsVideoInfoPayload( )
    {
        using var doc = JsonDocument.Parse("""{"result":{"video_info":{"play_check":{"play_detail":"PLAY_PREVIEW"}}}}""");

        Assert.Throws<PreviewOnlyException>(( ) => PlayUrlResponse.ThrowIfPlayRestricted(doc.RootElement));
    }
}
