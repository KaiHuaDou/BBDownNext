using System.IO;
using System.Text;
using System.Threading.Tasks;

namespace BBDown.Core.Tests;

public class DanmakuUtilTests
{
    [Theory]
    [InlineData(0, "0:00:00.00")]
    [InlineData(5.5, "0:00:05.50")]
    [InlineData(65.5, "0:01:05.50")]
    [InlineData(3661.25, "1:01:01.25")]
    [InlineData(36000, "10:00:00.00")]
    // 边界进位，历史实现会产出 0:59:60.00 / 0:00:60.00
    [InlineData(3599.999, "1:00:00.00")]
    [InlineData(59.999, "0:01:00.00")]
    public void ComputeTime_FormatsAssTimestamp(double second, string expected)
    {
        Assert.Equal(expected, DanmakuUtil.DanmakuItem.ComputeTime(second));
    }

    [Fact]
    public void UpdatePosition_AssignsLinesTopDown( )
    {
        var controller = new DanmakuUtil.PositionController( );

        Assert.Equal(0, controller.UpdatePosition(1, 0, 10));
        Assert.Equal(40, controller.UpdatePosition(1, 0, 10));
        Assert.Equal(80, controller.UpdatePosition(1, 0, 10));
    }

    [Fact]
    public void UpdatePosition_ReturnsMinusOneWhenAllLinesBusy( )
    {
        var controller = new DanmakuUtil.PositionController( );

        // 1080 * 50% / 40 = 13 行
        for (var i = 0; i < 13; i++)
        {
            Assert.Equal(i * 40, controller.UpdatePosition(2, 0, 4));
        }

        Assert.Equal(-1, controller.UpdatePosition(2, 0, 4));
    }

    [Fact]
    public void UpdatePosition_ReusesLineAfterItExpires( )
    {
        var controller = new DanmakuUtil.PositionController( );

        Assert.Equal(0, controller.UpdatePosition(2, 0, 4));
        Assert.Equal(40, controller.UpdatePosition(2, 0, 4));
        // 顶部弹幕停留 4 秒，此刻第一行刚好释放
        Assert.Equal(0, controller.UpdatePosition(2, 4.0, 4));
    }

    [Fact]
    public void UpdatePosition_TracksEachModeIndependently( )
    {
        var controller = new DanmakuUtil.PositionController( );

        Assert.Equal(0, controller.UpdatePosition(1, 0, 4));
        Assert.Equal(0, controller.UpdatePosition(2, 0, 4));
        Assert.Equal(0, controller.UpdatePosition(3, 0, 4));
        Assert.Equal(40, controller.UpdatePosition(1, 0, 4));
    }

    [Fact]
    public void ParseXml_ReadsModeColorAndTiming( )
    {
        const string xml = """
        <?xml version="1.0" encoding="UTF-8"?>
        <i>
          <d p="10.5,1,25,16777215,1600000000,0,abc,1001">滚动弹幕</d>
          <d p="20.25,5,25,16711680,1600000001,0,abc,1002">顶部弹幕</d>
          <d p="30,4,25,255,1600000002,0,abc,1003">底部弹幕</d>
          <d p="40,1,25">字段不足</d>
        </i>
        """;

        var danmakus = ParseInlineXml(xml);

        Assert.NotNull(danmakus);
        Assert.Equal(3, danmakus.Length);

        var move = danmakus[0];
        Assert.Equal("滚动弹幕", move.Content);
        Assert.Equal(1, move.DanmakuMode);
        Assert.Equal(10.5, move.Second);
        Assert.Equal("0:00:10.50", move.StartTime);
        Assert.Equal("0:00:18.50", move.EndTime);
        Assert.Equal("FFFFFF", move.Color);
        Assert.Equal("25", move.FontSize);
        Assert.Equal("1600000000", move.Timestamp);

        var top = danmakus[1];
        Assert.Equal(2, top.DanmakuMode);
        Assert.Equal("0:00:24.25", top.EndTime);
        Assert.Equal("FF0000", top.Color);

        var bottom = danmakus[2];
        Assert.Equal(3, bottom.DanmakuMode);
        Assert.Equal("0000FF", bottom.Color);
    }

    [Fact]
    public void ParseXml_ReturnsNullOnMalformedDocument( )
    {
        Assert.Null(ParseInlineXml("这不是 xml"));
    }

    // 端点对无弹幕视频返回空响应，ParseXml 的 null 约定供上层按「没有弹幕」分流
    [Fact]
    public void ParseXml_ReturnsNullOnEmptyContent( )
    {
        Assert.Null(ParseInlineXml(""));
    }

    [Fact]
    public void ParseXml_ReturnsEmptyWhenNoDanmakuNode( )
    {
        var danmakus = ParseInlineXml("<i></i>");

        Assert.NotNull(danmakus);
        Assert.Empty(danmakus);
    }

    private static DanmakuUtil.DanmakuItem[]? ParseInlineXml(string content)
    {
        return DanmakuUtil.ParseXml(new MemoryStream(Encoding.UTF8.GetBytes(content)));
    }

    // B 站 XML 颜色是整数 RGB，ASS 的 \c&H...& 却是 BGR 字节序，直接照搬会让红蓝对调
    [Theory]
    [InlineData("FFFFFF", "FFFFFF")]   // 白：BGR 不变
    [InlineData("FF0000", "0000FF")]   // 红 → 蓝
    [InlineData("0000FF", "FF0000")]   // 蓝 → 红
    [InlineData("00FF00", "00FF00")]   // 绿：BGR 不变
    [InlineData("123456", "563412")]   // 通用：低位换高位
    public void ToAssColor_SwapsRgbToBgr(string rgb, string expected)
    {
        Assert.Equal(expected, DanmakuUtil.ToAssColor(rgb));
    }

    [Fact]
    public void ToAssColor_ReturnsInputWhenNotHex( )
    {
        // 解析失败原样返回，交由下游 ASS 渲染器报错，而非静默替换成错误颜色
        Assert.Equal("nothex", DanmakuUtil.ToAssColor("nothex"));
    }

    [Theory]
    [InlineData("1", 1)]    // 滚动
    [InlineData("2", 1)]    // 逆向弹幕按滚动渲染
    [InlineData("3", 1)]    // 高级弹幕按滚动渲染
    [InlineData("4", 3)]    // 底部
    [InlineData("5", 2)]    // 顶部
    [InlineData("7", 1)]    // BAS 弹幕按滚动渲染
    public void DanmakuItem_MapsModeAttribute(string modeAttr, int expectedMode)
    {
        var item = new DanmakuUtil.DanmakuItem(ParseAttrs($"10.0,{modeAttr},25,16777215,1600000000"), "内容");

        Assert.Equal(expectedMode, item.DanmakuMode);
        Assert.Equal("内容", item.Content);
    }

    [Fact]
    public void DanmakuItem_CarriesFontSizeAndTimestamp( )
    {
        var item = new DanmakuUtil.DanmakuItem(ParseAttrs("10.5,1,36,16711680,1600000001"), "内容");

        Assert.Equal("36", item.FontSize);
        Assert.Equal("1600000001", item.Timestamp);
        Assert.Equal(10.5, item.Second);
        Assert.Equal("0:00:10.50", item.StartTime);
    }

    // B 站颜色值偶见超 int 上限的脏数据，TryParse 失败须回落默认白色而非抛出
    [Fact]
    public void DanmakuItem_ColorBeyondIntRange_FallsBackToDefaultWhite( )
    {
        var item = new DanmakuUtil.DanmakuItem(ParseAttrs("10.0,1,25,99999999999,1600000000"), "内容");

        Assert.Equal("FFFFFF", item.Color);
    }

    // 负值颜色按低位 24bit 掩码解释（-1 即 0xFFFFFF）
    [Fact]
    public void DanmakuItem_NegativeColor_MaskedToRgb( )
    {
        var item = new DanmakuUtil.DanmakuItem(ParseAttrs("10.0,1,25,-1,1600000000"), "内容");

        Assert.Equal("FFFFFF", item.Color);
    }

    [Theory]
    [InlineData("16711680", "FF0000")]   // 红
    [InlineData("255", "0000FF")]        // 蓝
    public void DanmakuItem_ColorConvertedFromDecimalRgb(string colorAttr, string expected)
    {
        var item = new DanmakuUtil.DanmakuItem(ParseAttrs($"10.0,1,25,{colorAttr},1600000000"), "内容");

        Assert.Equal(expected, item.Color);
    }

    // 与 ParseXml 的消费方式一致：p 属性按逗号切分后整组传入
    private static string[] ParseAttrs(string p)
    {
        return p.Split(',');
    }

    // 完整模式的弹幕只在内存里，XML 产物由回写得到：写出的文件必须能被解析路径读回同构数据
    [Fact]
    public async Task SaveAsXmlAsync_WritesXmlThatParsesBack( )
    {
        DanmakuUtil.DanmakuItem[] items =
        [
            new(["12.34", "1", "25", "16777215", "1600000000", "0", "abc", "123"], "正常<&>弹幕"),
        ];
        var stream = new MemoryStream( );

        await DanmakuUtil.SaveAsXmlAsync(items, stream, TestContext.Current.CancellationToken);

        var back = Assert.Single(DanmakuUtil.ParseXml(new MemoryStream(stream.ToArray( )))!);
        Assert.Equal("正常<&>弹幕", back.Content);
        Assert.Equal("12.34,1,25,16777215,1600000000,0,abc,123", back.P);
    }

    // 控制字符非法、代理对合法：只替换非法字符，一条脏弹幕不能毁掉整份文件
    [Fact]
    public async Task SaveAsXmlAsync_ReplacesControlChar( )
    {
        var back = await WriteAndParseAsync("😀\u0001弹幕");

        Assert.Equal("😀\uFFFD弹幕", back.Content);
    }

    // 孤立代理项在 UTF-16 里是合法 string，XML 不允许：构造时给值，避免用例序列化非法字符
    [Fact]
    public async Task SaveAsXmlAsync_ReplacesLoneSurrogate( )
    {
        var back = await WriteAndParseAsync(new string(['\uD800', 'x']));

        Assert.Equal(new string(['\uFFFD', 'x']), back.Content);
    }

    private static async Task<DanmakuUtil.DanmakuItem> WriteAndParseAsync(string content)
    {
        DanmakuUtil.DanmakuItem[] items =
        [
            new(["1", "1", "25", "16777215", "1600000000", "0", "abc", "1"], content),
        ];
        var stream = new MemoryStream( );

        await DanmakuUtil.SaveAsXmlAsync(items, stream, TestContext.Current.CancellationToken);

        return Assert.Single(DanmakuUtil.ParseXml(new MemoryStream(stream.ToArray( )))!);
    }
}
