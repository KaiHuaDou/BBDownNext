using System;
using System.Text.Json;

using static BBDown.Core.Util.JsonUtil;

namespace BBDown.Core.PlayUrl;

/// <summary>
/// playurl 响应形状导航：定位有效载荷节点（data / result / video_info）、大会员限制判定
/// 纯导航、无 IO，输入是已解析好的 <see cref="JsonElement"/>
/// </summary>
internal static class PlayUrlResponse
{
    // playurl 接口对大会员限制没有专用错误码，只能认 message 文案；不同端点分别用 message / msg
    internal static bool IsVipRestricted(string webJson)
    {
        try
        {
            using var doc = JsonDocument.Parse(webJson);
            if (doc.RootElement.ValueKind != JsonValueKind.Object)
            {
                return false;
            }

            foreach (var key in VipRestrictionMessageKeys)
            {
                if (doc.RootElement.TryGetProperty(key, out var message)
                    && message.ValueKind == JsonValueKind.String
                    && message.GetString( ) == "大会员专享限制")
                {
                    return true;
                }
            }

            return false;
        }
        catch (JsonException)
        {
            return false;
        }
    }

    private static readonly string[] VipRestrictionMessageKeys = ["message", "msg"];

    // 风控人机验证的凭据：HTTP 200、code=0，数据根下只有 v_voucher，既无 dash 也无 durl
    // 抛出可读错误，使其与 code=-352 同等待遇：按重试设置退避重来，而不是静默产出空轨道
    internal static void ThrowIfRiskControlled(JsonElement root)
    {
        if (!IsRiskControlled(root)
            && !(TryGetObject(root, "data", out var data) && IsRiskControlled(data))
            && !(TryGetObject(root, "result", out var result) && IsRiskControlled(result)))
        {
            return;
        }

        throw new InvalidOperationException(
            $"播放信息被风控拦截：接口要求人机验证（{VoucherName}），未返回任何播放地址。请稍后重试；若持续出现，请在浏览器打开该视频完成验证后再运行");
    }

    private const string VoucherName = "v_voucher";

    private static bool IsRiskControlled(JsonElement root)
    {
        return root.ValueKind == JsonValueKind.Object
               && root.TryGetProperty(VoucherName, out var voucher)
               && voucher.ValueKind == JsonValueKind.String
               && !string.IsNullOrEmpty(voucher.GetString( ));
    }

    // play_check 的播放范围：表达「当前身份能拿到多少内容」，与记录限制原因的 limit_play_reason 正交
    internal enum PlayScope
    {
        Unknown,
        Whole,
        Preview,
        None,
    }

    // 明确的限制原因优先于播放范围；只有原因是空的才按范围给提示。
    // 范围未知（部分端点用别的取值）时不拦：取值演进不能把正常可播的响应判成受限
    internal static void ThrowIfPlayRestricted(JsonElement root)
    {
        if (!TryFindRestriction(root, out var reason, out var detail))
        {
            return;
        }

        var hasReason = reason.Length != 0;
        var scope = ClassifyScope(detail);
        if (!hasReason && scope is PlayScope.Whole or PlayScope.Unknown)
        {
            return;
        }

        var message = reason switch
        {
            "AREA_LIMIT" => "当前番剧/视频存在区域限制，接口返回不可播放",
            "PAY_LIMIT" => "当前番剧/视频存在付费限制，接口返回不可播放",
            "VIP_LIMIT" => "当前番剧/视频需要大会员权限，接口返回不可播放",
            "TIME_LOCK" => "当前番剧/视频尚未到可播放时间，接口返回不可播放",
            _ when !hasReason && scope == PlayScope.Preview =>
                "当前番剧/视频仅提供试看片段：请登录（Cookie / --access-token）并在需要时开通大会员",
            _ when !hasReason && scope == PlayScope.None =>
                "当前番剧/视频对当前账号完全不可播放：可能未登录、非大会员，或内容已下架、受地区限制",
            _ => "当前番剧/视频存在播放限制，接口返回不可播放",
        };
        var detailText = $"{message}（limit_play_reason={reason}，play_detail={detail}）";
        // 仅试看与 is_preview=1 同属「拿不到正片」，沿用同一异常类型；其余限制重试也不会变化
        if (!hasReason && scope == PlayScope.Preview)
        {
            throw new PreviewOnlyException(detailText);
        }

        throw new PlayRestrictedException(detailText);
    }

    internal static PlayScope ClassifyScope(string detail)
    {
        return detail.ToUpperInvariant( ) switch
        {
            "PLAY_WHOLE" or "WHOLE" or "PLAY_ALL" or "ALL" => PlayScope.Whole,
            "PLAY_PREVIEW" or "PREVIEW" => PlayScope.Preview,
            "PLAY_NONE" or "NONE" => PlayScope.None,
            _ => PlayScope.Unknown,
        };
    }

    // play_check 可能挂在响应根、data、result 或 result.video_info 等多层节点下；少数响应只给 play_video_type
    private static bool TryFindRestriction(JsonElement element, out string reason, out string detail)
    {
        return TryFindRestriction(element, ContainerDepth, out reason, out detail);
    }

    private const int ContainerDepth = 3;

    private static readonly string[] ContainerNames = ["data", "result", "video_info"];

    private static bool TryFindRestriction(JsonElement element, int depth, out string reason, out string detail)
    {
        reason = "";
        detail = "";
        if (depth < 0 || element.ValueKind != JsonValueKind.Object)
        {
            return false;
        }

        if (TryReadRestriction(element, out reason, out detail))
        {
            return true;
        }

        foreach (var name in ContainerNames)
        {
            if (element.TryGetProperty(name, out var child)
                && TryFindRestriction(child, depth - 1, out reason, out detail))
            {
                return true;
            }
        }

        return false;
    }

    private static bool TryReadRestriction(JsonElement container, out string reason, out string detail)
    {
        reason = "";
        detail = "";
        if (container.ValueKind != JsonValueKind.Object)
        {
            return false;
        }

        var hasPlayCheck = container.TryGetProperty("play_check", out var playCheck)
                           && playCheck.ValueKind == JsonValueKind.Object;
        if (hasPlayCheck)
        {
            reason = ReadString(playCheck, "limit_play_reason");
            detail = ReadString(playCheck, "play_detail");
        }

        if (detail.Length == 0)
        {
            detail = ReadString(container, "play_video_type");
        }

        return hasPlayCheck || detail.Length != 0;
    }

    private static string ReadString(JsonElement container, string name)
    {
        return container.ValueKind == JsonValueKind.Object
               && container.TryGetProperty(name, out var value)
               && value.ValueKind == JsonValueKind.String
            ? value.GetString( )!.Trim( )
            : "";
    }

    // data 节点一次性判断完；v2 接口把有效载荷藏在 result.video_info 下
    internal static string? ResolveDataNodeName(JsonElement data)
    {
        if (data.ValueKind != JsonValueKind.Object)
        {
            return null;
        }

        if (data.TryGetProperty("result", out var result) && result.ValueKind == JsonValueKind.Object)
        {
            return HasObject(result, "video_info") ? "video_info" : "result";
        }

        return HasObject(data, "data") ? "data" : null;
    }

    internal static JsonElement GetRootNode(JsonElement data, string? nodeName)
    {
        return nodeName switch
        {
            null => data,
            "video_info" => data.GetProperty("result").GetProperty("video_info"),
            _ => data.GetProperty(nodeName)
        };
    }

    // TV UGC 先不带 is_proj 请求：横屏稿件返回无水印源，竖屏稿件只下发 480P
    // 响应视频轨为竖屏且最高档不超过 480P 时需要带 is_proj=1 重取
    internal static bool NeedsTvProjection(string json)
    {
        try
        {
            using var doc = JsonDocument.Parse(json);
            var root = GetRootNode(doc.RootElement, ResolveDataNodeName(doc.RootElement));
            var video = ArrayAtPath(root, "dash", "video");
            if (video is not { Count: > 0 })
            {
                return false;
            }

            var width = ReadLong(video[0], "width");
            var height = ReadLong(video[0], "height");
            if (width <= 0 || height <= width)
            {
                return false;
            }

            var rank480 = Config.QualityRank("32");
            return video.TrueForAll(node => Config.QualityRank(ReadText(node, "id")) >= rank480);
        }
        catch (JsonException)
        {
            return false;
        }
    }

    // 试看判定：payload 节点 is_preview=1（数字或布尔）即仅含试看片段（未登录 / 权限不足的典型表现）
    // 仅此一个内容态判定；播放端其它拒绝原因（DRM 等）不属解析层职责，不解读
    internal static bool IsPreview(JsonElement payload)
    {
        if (payload.ValueKind != JsonValueKind.Object || !payload.TryGetProperty("is_preview", out var preview))
        {
            return false;
        }

        return preview.ValueKind == JsonValueKind.True || ReadLong(preview) == 1;
    }
}
