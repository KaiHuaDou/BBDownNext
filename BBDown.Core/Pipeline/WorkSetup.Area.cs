using System;
using System.Linq;

using static BBDown.Core.Logger;

namespace BBDown.Core.Pipeline;

public static partial class WorkSetup
{
    // 区域代理的 area 取值域，CLI 与 serve 共用，避免任意文本被拼进 playurl query
    private static readonly string[] AreaCodes = ["cn", "hk", "tw", "th"];

    // area 仅在 --host 指向区域代理且通道为 web / intl 时生效：
    // tv 通道走 --tv-host 且不带 area，app 通道走固定 gRPC 域，官方主站按 IP 判区域
    private static string NormalizeArea(string? area, ApiType api, string host, string token)
    {
        var value = area?.Trim( ) ?? "";
        if (value.Length == 0)
        {
            return "";
        }

        var code = AreaCodes.FirstOrDefault(c => c.Equals(value, StringComparison.OrdinalIgnoreCase));
        if (code is null)
        {
            LogWarn($"忽略无效区域：{value}（可选 cn / hk / tw / th）");
            return "";
        }

        if (api is not (ApiType.Web or ApiType.Intl) || host == BiliApi.MainHost)
        {
            LogWarn($"区域 {code} 仅在 --host 指向区域代理且 --api web / intl 时生效");
            return "";
        }

        if (token.Length == 0)
        {
            LogWarn("区域代理请求未携带 access_token，部分清晰度需要登录授权");
        }

        return code;
    }
}
