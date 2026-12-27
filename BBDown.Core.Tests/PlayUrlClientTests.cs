using System;
using System.Linq;

using BBDown.Core.PlayUrl;

using static BBDown.Core.Util.SignUtil;

namespace BBDown.Core.Tests;

/// <summary>
/// 大会员网页解析的播放页地址构造（纯函数部分）
/// 真实抓取与 window.__playinfo__ 抠取依赖网络，一律不测（见 AGENTS.md「测试范围约定」）
/// </summary>
public class PlayUrlClientTests
{
    // UGC 默认不带 is_proj：横屏稿件带该参数会取到带平台水印的 tvproj 流
    [Fact]
    public void BuildTvQuery_UgcOmitsProjectionByDefault( )
    {
        var req = new PlayUrlRequest(new ResourceId.Av(1), "1", "2", "", ApiType.Tv, "", AppConfig.Empty);

        Assert.DoesNotContain("is_proj", PlayUrlClient.BuildTvQuery(req, "0"));
    }

    // 竖屏稿件不带 is_proj 只下发 480P，重取时显式带上
    [Fact]
    public void BuildTvQuery_UgcWithProjectionAddsFlag( )
    {
        var req = new PlayUrlRequest(new ResourceId.Av(1), "1", "2", "", ApiType.Tv, "", AppConfig.Empty);

        Assert.Contains("&is_proj=1&", PlayUrlClient.BuildTvQuery(req, "0", true));
    }

    // 番剧无该参数的收益，保持请求不变
    [Fact]
    public void BuildTvQuery_BangumiOmitsProjectionFlag( )
    {
        var req = new PlayUrlRequest(new ResourceId.Ep(123), "1", "2", "123", ApiType.Tv, "", AppConfig.Empty);

        Assert.DoesNotContain("is_proj", PlayUrlClient.BuildTvQuery(req, "0", true));
    }

    [Fact]
    public void BuildWebPageUrl_OfficialHost_KeepsOriginalForm( )
    {
        Assert.Equal("https://www.bilibili.com/bangumi/play/ep123",
            PlayUrlClient.BuildWebPageUrl(false, "123", BiliApi.MainHost));
    }

    [Fact]
    public void BuildWebPageUrl_CheeseUsesCheesePath( )
    {
        Assert.Equal("https://www.bilibili.com/cheese/play/ep123",
            PlayUrlClient.BuildWebPageUrl(true, "123", BiliApi.MainHost));
    }

    // 镜像站（--ep-host）同样提供该路径：硬编码官方域名会让镜像站用户被重定向回可能不可达的官方站
    [Theory]
    [InlineData(false, "https://mirror.example.com/bangumi/play/ep123")]
    [InlineData(true, "https://mirror.example.com/cheese/play/ep123")]
    public void BuildWebPageUrl_FollowsConfiguredEpHost(bool cheese, string expected)
    {
        Assert.Equal(expected, PlayUrlClient.BuildWebPageUrl(cheese, "123", "mirror.example.com"));
    }

    // v1 回退网关：番剧走 /pgc/，课程按既有约定把 /pgc/ 段替换为 /pugv/
    [Theory]
    [InlineData(false, "https://api.example.com/pgc/player/web/playurl?")]
    [InlineData(true, "https://api.example.com/pugv/player/web/playurl?")]
    public void BuildLegacyApi_FollowsCheesePath(bool cheese, string expected)
    {
        Assert.Equal(expected, PlayUrlClient.BuildLegacyApi(cheese, "api.example.com"));
    }

    [Fact]
    public void BuildWebQuery_AreaWithToken_IncludesAccessKeyAndArea( )
    {
        var cfg = AppConfig.Empty with { Area = "hk", Token = "abc123" };
        var req = new PlayUrlRequest(new ResourceId.Av(1), "1", "2", "", ApiType.Web, "", cfg);

        var query = PlayUrlClient.BuildWebQuery(req, "0");

        Assert.Contains("&access_key=abc123&area=hk", query);
    }

    [Fact]
    public void BuildWebQuery_AreaWithoutToken_OmitsEmptyAccessKey( )
    {
        var cfg = AppConfig.Empty with { Area = "hk" };
        var req = new PlayUrlRequest(new ResourceId.Av(1), "1", "2", "", ApiType.Web, "", cfg);

        var query = PlayUrlClient.BuildWebQuery(req, "0");

        Assert.Contains("&area=hk", query);
        Assert.DoesNotContain("access_key", query);
    }

    [Theory]
    [InlineData("", "th")]
    [InlineData("hk", "hk")]
    public void BuildIntlQuery_ProxySignsSortedParams(string area, string expectedArea)
    {
        var cfg = AppConfig.Empty with { Host = "proxy.example.com", Area = area, Token = "abc123" };
        var req = new PlayUrlRequest(new ResourceId.Ep(123), "1", "2", "123", ApiType.Intl, "", cfg);

        var url = PlayUrlClient.BuildIntlQuery(req, "0", "0");
        var query = url[(url.IndexOf('?') + 1)..];
        var split = query.LastIndexOf("&sign=", StringComparison.Ordinal);
        var param = query[..split];
        var sign = query[(split + "&sign=".Length)..];
        var keys = param.Split('&').Select(pair => pair.Split('=')[0]).ToArray( );

        Assert.StartsWith("https://proxy.example.com", url);
        Assert.Equal(keys.OrderBy(key => key, StringComparer.Ordinal), keys);
        Assert.Contains($"area={expectedArea}", param);
        Assert.Contains($"appkey={BiliApi.BstarAppKey}", param);
        Assert.Equal(AppSign(param, BiliApi.BstarAppSecret), sign);
    }

    [Fact]
    public void BuildIntlQuery_OfficialHost_OmitsProxySignature( )
    {
        var cfg = AppConfig.Empty with { Area = "hk" };
        var req = new PlayUrlRequest(new ResourceId.Ep(123), "1", "2", "123", ApiType.Intl, "", cfg);

        var url = PlayUrlClient.BuildIntlQuery(req, "0", "0");

        Assert.StartsWith($"https://{BiliApi.IntlWebHost}", url);
        Assert.DoesNotContain("area=", url);
        Assert.DoesNotContain("sign=", url);
        Assert.DoesNotContain("access_key", url);
    }
}
