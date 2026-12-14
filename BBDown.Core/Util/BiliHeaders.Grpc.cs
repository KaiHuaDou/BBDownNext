using System;
using System.Collections.Generic;

using BBDown.Core.Protobuf;

using Google.Protobuf;

namespace BBDown.Core.Util;

/// <summary>
/// APP gRPC 端点（PlayView / DmView / DmSegMobile）共用的请求头：Host 取端点地址，其余为客户端标志与鉴权
/// 未登录不带 authorization；请求体由 <see cref="GrpcUtil.PackMessage"/> 压缩，故固定带 grpc-encoding
/// </summary>
public static partial class BiliHeaders
{
    private const string dalvikVer = "2.1.0";
    private const string osVer = "11";
    private const string brand = "M2012K11AC";
    private const string model = "Build/RKQ1.200826.002";
    private const string appVer = "7.32.0";
    private const int build = 7320200; // 新版才能抓到配音
    private const string channel = "xiaomi_cn_tv.danmaku.bili_zm20200902";
    private const Network.Types.TYPE networkType = Network.Types.TYPE.Wifi;
    private const string networkOid = "46007";
    private const string cronet = "1.36.1";
    private const string mobiApp = "android";
    private const string fawkesAppKey = "android64";
    private const string sessionId = "dedf8669";
    private const string platform = "android";
    private const string env = "prod";
    private const int appId = 1;
    private const string region = "CN";
    private const string language = "zh";

    // 入参是完整端点地址而非主机名：Host 头必须与 TLS 的 SNI 一致
    // 交给调用方传主机名就会出现「Host 写死、目标已迁移」的不一致
    internal static Dictionary<string, string> GetGrpcHeaders(AppConfig cfg, string api)
    {
        var headers = new Dictionary<string, string>( )
        {
            ["Host"] = new Uri(api).Host,
            ["user-agent"] = $"Dalvik/{dalvikVer} (Linux; U; Android {osVer}; {brand} {model}) {appVer} os/android model/{brand} mobi_app/android build/{build} channel/{channel} innerVer/{build} osVer/{osVer} network/2 grpc-java-cronet/{cronet}",
            ["te"] = "trailers",
            ["x-bili-fawkes-req-bin"] = GenerateFawkesReqBin( ),
            ["x-bili-metadata-bin"] = GenerateMetadataBin(cfg.Token),
            ["x-bili-device-bin"] = GenerateDeviceBin( ),
            ["x-bili-network-bin"] = GenerateNetworkBin( ),
            ["x-bili-restriction-bin"] = "",
            ["x-bili-locale-bin"] = GenerateLocaleBin( ),
            ["x-bili-exps-bin"] = "",
            ["grpc-encoding"] = "gzip",
            ["grpc-accept-encoding"] = "identity,gzip",
            ["grpc-timeout"] = "17996161u",
        };
        // 未登录不发送鉴权头
        if (cfg.Token.Length != 0)
        {
            headers["authorization"] = $"identify_v1 {cfg.Token}";
        }

        return headers;
    }

    private static string GenerateLocaleBin( )
    {
        var obj = new Locale
        {
            CLocale = new Locale.Types.LocaleIds
            {
                Language = language,
                Region = region
            }
        };
        return Convert.ToBase64String(obj.ToByteArray( ));
    }

    private static string GenerateNetworkBin( )
    {
        var obj = new Network
        {
            Type = networkType,
            Oid = networkOid
        };
        return Convert.ToBase64String(obj.ToByteArray( ));
    }

    private static string GenerateDeviceBin( )
    {
        var obj = new Device
        {
            AppId = appId,
            Build = build,
            Buvid = Buvid.Value,
            MobiApp = mobiApp,
            Platform = platform,
            Channel = channel,
            Brand = brand,
            Model = model,
            Osver = osVer
        };
        return Convert.ToBase64String(obj.ToByteArray( ));
    }

    private static string GenerateMetadataBin(string accessKey)
    {
        var obj = new Metadata
        {
            AccessKey = accessKey,
            MobiApp = mobiApp,
            Build = build,
            Channel = channel,
            Buvid = Buvid.Value,
            Platform = platform
        };
        return Convert.ToBase64String(obj.ToByteArray( ));
    }

    private static string GenerateFawkesReqBin( )
    {
        var obj = new FawkesReq
        {
            Appkey = fawkesAppKey,
            Env = env,
            SessionId = sessionId
        };
        return Convert.ToBase64String(obj.ToByteArray( ));
    }
}
