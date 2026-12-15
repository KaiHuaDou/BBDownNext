namespace BBDown.Core.Tests;

public class DanmakuFormatInfoTests
{
    [Theory]
    [InlineData("xml", DanmakuFormat.Xml)]
    [InlineData("ass", DanmakuFormat.Ass)]
    [InlineData("XML", DanmakuFormat.Xml)]
    [InlineData("Ass", DanmakuFormat.Ass)]
    public void FromFormatName_KnownNames(string name, DanmakuFormat expected)
    {
        Assert.Equal(expected, DanmakuFormatInfo.FromFormatName(name));
    }

    [Theory]
    [InlineData("json")]
    [InlineData("")]
    [InlineData(" srt")]
    public void FromFormatName_FallsBackToXml(string name)
    {
        // 未知值回退到 Xml（默认格式）
        Assert.Equal(DanmakuFormat.Xml, DanmakuFormatInfo.FromFormatName(name));
    }

    [Theory]
    [InlineData("xml")]
    [InlineData("XML")]
    [InlineData("Ass")]
    public void AllFormatNames_Contains_IgnoresCase(string name)
    {
        Assert.Contains(name, DanmakuFormatInfo.AllFormatNames);
    }
}
