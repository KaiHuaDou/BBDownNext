using BBDown.Core.Media;
using BBDown.Core.Protobuf;

namespace BBDown.Core.Tests;

public class DanmakuFetcherTests
{
    [Theory]
    [InlineData(0, 100)]
    [InlineData(1, 1)]
    [InlineData(199, 1)]
    [InlineData(360, 1)]
    [InlineData(361, 2)]
    [InlineData(2560, 8)]
    public void SegmentCount_DurationSeconds_ReturnsCeiling(int duration, int expected)
    {
        Assert.Equal(expected, DanmakuFetcher.SegmentCount(duration));
    }

    // 空分段与越界段由服务端以 grpc-status 2 / -304 表示，其它状态一律按失败处理
    [Theory]
    [InlineData("2", "-304", true)]
    [InlineData("0", null, false)]
    [InlineData(null, null, false)]
    [InlineData("2", "-400", false)]
    [InlineData("2", null, false)]
    public void IsEmptySegment_GrpcStatus_DetectsEmpty(string? status, string? message, bool expected)
    {
        Assert.Equal(expected, DanmakuFetcher.IsEmptySegment(status, message));
    }

    [Fact]
    public void ToItem_MapsProgressModeColorPoolAndRowId( )
    {
        var item = DanmakuFetcher.ToItem(new DanmakuElem
        {
            Id = 1,
            Progress = 12340,
            Mode = 4,
            Fontsize = 25,
            Color = 16777215,
            MidHash = "abc",
            Content = "底部弹幕",
            Ctime = 1600000000,
            Pool = 3,
            IdStr = "59043881",
        });

        Assert.Equal("底部弹幕", item.Content);
        Assert.Equal(3, item.DanmakuMode);
        Assert.Equal("FFFFFF", item.Color);
        Assert.Equal(12.34, item.Second, 3);
        Assert.Equal("0:00:12.34", item.StartTime);
        Assert.Equal("12.34,4,25,16777215,1600000000,3,abc,59043881", item.P);
    }

    // 服务端少数条目没有 id_str，dmid 回落为数值 id，p 属性仍有 8 项
    [Fact]
    public void ToItem_MissingIdStr_FallsBackToNumericId( )
    {
        var item = DanmakuFetcher.ToItem(new DanmakuElem { Id = 9876543210, Progress = 1000, Mode = 1, Content = "内容" });

        Assert.EndsWith(",9876543210", item.P);
    }
}
