namespace BBDown.Core;

/// <summary>API 解析通道。单值选择，取代 WEB / TV / APP / INTL 的多布尔开关。</summary>
public enum ApiType
{
    /// <summary>
    /// 网页接口通道，需要 WBI 签名，UGC 内容需 Cookie
    /// </summary>
    Web = 0,
    /// <summary>
    /// TV 端接口通道，需 TV access_token，番剧与大会员内容经此通道
    /// </summary>
    Tv = 1,
    /// <summary>
    /// APP 端 gRPC 接口通道，番剧只下发 HEVC
    /// </summary>
    App = 2,
    /// <summary>
    /// 国际版接口通道，东南亚区域，需 access_token
    /// </summary>
    Intl = 3,
}

/// <summary>API 通道名解析，CLI 与 serve 共用，忽略大小写。</summary>
public static class ApiTypeUtil
{
    /// <summary>解析 API 通道名，忽略大小写；未知值返回 null，由调用方决定报错或回落。</summary>
    public static ApiType? TryParse(string? value)
    {
        return value?.Trim( ).ToUpperInvariant( ) switch
        {
            "WEB" => ApiType.Web,
            "TV" => ApiType.Tv,
            "APP" => ApiType.App,
            "INTL" => ApiType.Intl,
            _ => null,
        };
    }
}
