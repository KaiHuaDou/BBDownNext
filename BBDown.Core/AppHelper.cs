using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Threading;
using System.Threading.Tasks;

using BBDown.Core.Protobuf;
using BBDown.Core.Util;

using Google.Protobuf;

using static BBDown.Core.Logger;
using static BBDown.Core.Util.HTTPUtil;

namespace BBDown.Core;

internal static class AppHelper
{
    public static async Task<PlayViewReply> DoReqAsync(string aid, string cid, string epId, bool bangumi, string encoding, AppConfig cfg, CancellationToken ct = default)
    {
        var api = bangumi ? BiliApi.GrpcPgcPlayView : BiliApi.GrpcPlayView;
        var headers = BiliHeaders.GetGrpcHeaders(cfg, api);
        // header 含 authorization(identify_v1 <token>) 等凭据，写入前打码，避免明文 token 进调试日志
        LogDebug("App-Req-Headers: {0}", Redactor.Headers(headers));

        byte[] body;
        // 只有 pgc 接口才有配音和片头尾信息
        if (bangumi)
        {
            if (!string.IsNullOrEmpty(encoding) && encoding != "HEVC")
            {
                LogWarn("APP 的番剧不支持 HEVC 以外的编码。");
            }

            body = GetPayload(Num(epId, nameof(epId)), Num(cid, nameof(cid)), PlayViewReq.Types.CodeType.Code265);
        }
        else
        {
            body = GetPayload(Num(aid, nameof(aid)), Num(cid, nameof(cid)), GetVideoCodeType(encoding));
        }

        return PlayViewReply.Parser.ParseFrom(GrpcUtil.ReadMessage(await GetPostResponseAsync(api, body, headers, ct)));
    }

    private static PlayViewReq.Types.CodeType GetVideoCodeType(string code)
    {
        return code switch
        {
            "AVC" => PlayViewReq.Types.CodeType.Code264,
            "AV1" => PlayViewReq.Types.CodeType.Codeav1,
            // HEVC 与未知编码统一按 HEVC 处理
            _ => PlayViewReq.Types.CodeType.Code265
        };
    }

    // id 来自上游 JSON，非数字时 Convert.ToInt64 抛 FormatException，诊断信息里看不出是哪个字段坏了
    private static long Num(string value, string name)
    {
        return long.TryParse(value, NumberStyles.None, CultureInfo.InvariantCulture, out var parsed)
            ? parsed
            : throw new InvalidOperationException($"{name} 不是合法的数字：{value}");
    }

    private static byte[] GetPayload(long aid, long cid, PlayViewReq.Types.CodeType codec)
    {
        var obj = new PlayViewReq
        {
            EpId = aid,
            Cid = cid,
            // 固定请求最高档，实际可用画质由响应决定；传入 qn 反而会被服务端限流到该档
            Qn = 127,
            // 4048（dash/4K/HDR/杜比/8K/AV1）+ 16384（HDR Vivid 位，仅 APP 端有效）
            Fnval = 4048 | 16384,
            Fourk = true,
            Spmid = "main.ugc-video-detail.0.0",
            FromSpmid = "main.my-history.0.0",
            PreferCodecType = codec,
            Download = 0, //0:播放 1:flv 下载 2:dash 下载
            ForceHost = 2 //0:允许使用 ip 1:使用 http 2:使用 https
        };
        LogDebug("PayLoadPlain: {0}", JsonSerializer.Serialize(obj, JsonContext.Default.PlayViewReq));
        return GrpcUtil.PackMessage(obj.ToByteArray( ));
    }
}

[JsonSerializable(typeof(PlayViewReq))]
[JsonSerializable(typeof(PlayViewReply))]
[JsonSerializable(typeof(Dictionary<string, string>))]
internal partial class JsonContext : JsonSerializerContext;
