namespace BBDown.Core.Tests;

public class WorkSetupTests
{
    // area 仅作为区域代理的区域参数：host 为官方主站或通道为 tv / app 时不生效
    [Theory]
    [InlineData("cn", "cn")]
    [InlineData("hk", "hk")]
    [InlineData("tw", "tw")]
    [InlineData("th", "th")]
    [InlineData("TW", "tw")]
    [InlineData(" th ", "th")]
    [InlineData("th&fnval=0", "")]
    [InlineData("us", "")]
    public void ResolveConfig_Area_WebProxyMatchesWhitelistOrEmpty(string area, string expected)
    {
        var request = new DownloadRequest { Url = "av1", Area = area, Host = "proxy.example.com" };
        var config = WorkSetup.ResolveConfig(request, ApiType.Web);
        Assert.Equal(expected, config.Area);
    }

    [Theory]
    [InlineData(ApiType.Web, "")]
    [InlineData(ApiType.Intl, "")]
    [InlineData(ApiType.Tv, "proxy.example.com")]
    [InlineData(ApiType.App, "proxy.example.com")]
    public void ResolveConfig_Area_InactiveWithoutProxyOrOnOtherApis(ApiType api, string host)
    {
        var request = new DownloadRequest { Url = "av1", Area = "hk", Host = host };
        var config = WorkSetup.ResolveConfig(request, api);
        Assert.Equal("", config.Area);
    }

    // host 三兄弟为空串 / 纯空白时回落官方默认，避免拼出 https:///... 抛不可读的 UriFormatException
    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void ResolveConfig_BlankHost_FallsBackToBiliApi(string host)
    {
        var request = new DownloadRequest { Url = "av1", Host = host };
        var config = WorkSetup.ResolveConfig(request, ApiType.Web);
        Assert.Equal(BiliApi.MainHost, config.Host);
    }
}
