using BBDown.Core.Download;
using BBDown.Core.Media;

namespace BBDown.Core.Tests;

public class PagePlanTests
{
    // 内容集 × --info-only → 各阶段开关。--info-only 下产物开关全为 false，只解析
    [Theory]
    [InlineData("d", false, false, false, false, false, true, false, false, true)]
    [InlineData("D", false, false, false, false, false, true, false, false, true)]
    [InlineData("aD", false, true, true, true, false, true, false, false, true)]
    [InlineData("c", false, false, false, false, false, false, true, false, true)]
    [InlineData("s", false, false, false, true, true, false, false, false, true)]
    [InlineData("S", false, false, false, true, true, false, false, false, true)]
    [InlineData("o", false, false, false, false, false, false, false, false, false)]
    [InlineData("dc", false, false, false, false, false, true, true, false, true)]
    [InlineData("C", false, false, false, false, false, false, false, false, false)]
    [InlineData("m", false, false, false, false, false, false, false, false, false)]
    [InlineData("av", false, true, true, true, false, false, false, false, false)]
    [InlineData("avc", false, true, true, true, false, false, true, false, true)]
    [InlineData("avd", false, true, true, true, false, true, false, false, true)]
    [InlineData("avC", false, true, true, true, false, false, false, true, false)]
    [InlineData("avs", false, true, true, true, true, false, false, false, true)]
    [InlineData("d", true, false, true, true, false, false, false, false, false)]
    [InlineData("avC", true, false, true, true, false, false, false, false, false)]
    [InlineData("", false, false, false, false, false, false, false, false, false)]
    [InlineData("", true, false, true, true, false, false, false, false, false)]
    public void Stages_ContentFlags_ReturnExpected(
        string content, bool infoOnly,
        bool media, bool resolve, bool player, bool subtitles, bool danmaku, bool cover, bool muxCover, bool assets)
    {
        var plan = new PagePlan(ContentSelector.FromNormalizedString(content), infoOnly);

        Assert.Equal(media, plan.Media);
        Assert.Equal(resolve, plan.Resolve);
        Assert.Equal(player, plan.Player);
        Assert.Equal(subtitles, plan.Subtitles);
        Assert.Equal(danmaku, plan.Danmaku);
        Assert.Equal(cover, plan.Cover);
        Assert.Equal(muxCover, plan.MuxCover);
        Assert.Equal(assets, plan.Assets);
    }

    [Theory]
    [InlineData("d", false)]
    [InlineData("D", true)]
    [InlineData("dD", true)]
    [InlineData("aD", true)]
    [InlineData("av", false)]
    public void FullDanmaku_ContentFlags_ReturnExpected(string content, bool full)
    {
        var plan = new PagePlan(ContentSelector.FromNormalizedString(content), false);

        Assert.Equal(full, plan.FullDanmaku);
    }
}
