using System;
using System.Linq;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;

using BBDown.Core.Entity;
using BBDown.Core.PlayUrl;
using BBDown.Core.Util;

using static BBDown.Core.Logger;
using static BBDown.Core.Util.JsonUtil;

namespace BBDown.Core;

/// <summary>
/// 按通道取播放地址并展开轨道与配音
/// </summary>
public static class Parser
{
    /// <summary>
    /// 解析指定分 P 的播放地址，返回轨道、分段与配音
    /// </summary>
    /// <param name="aidOri">资源标识</param>
    /// <param name="aid">稿件 aid</param>
    /// <param name="cid">分 P 的 cid</param>
    /// <param name="epId">番剧单集 id；非番剧为空串</param>
    /// <param name="api">解析通道</param>
    /// <param name="encoding">所需编码；空串时取全部编码</param>
    /// <param name="cfg">凭据与 host 配置</param>
    /// <param name="qn">清晰度；`0` 表示默认</param>
    /// <param name="ct">取消令牌</param>
    public static async Task<ParsedResult> ExtractTracksAsync(ResourceId aidOri, string aid, string cid, string epId, ApiType api, string encoding, AppConfig cfg, string qn = "0", CancellationToken ct = default)
    {
        PlayUrlRequest req = new(aidOri, aid, cid, epId, api, encoding, cfg);

        if (req.Api == ApiType.App)
        {
            return await AppTrackReader.FetchAsync(req, ct);
        }

        // 一律按最高档单次请求：一次响应已含全部可用档位，免二压档位只在 MaxQn 响应出现，无需两次请求再取并集
        // 显式 qn 刻意忽略——FLV 交互选清晰度不生效是既定设计（FLV 强制最高清晰度），见 AGENTS.md「其他内容」
        // INTL 通道的 prefer_code_type 双请求按 qn 原样进行
        var effectiveQn = req.Api == ApiType.Intl ? qn : Config.MaxQn;
        ParsedResult result = new( )
        {
            RawResponse = await PlayUrlClient.FetchAsync(req, effectiveQn, ct: ct)
        };

        // TV UGC 不带 is_proj 才返回无水印源；响应为竖屏且最高只有 480P 时带 is_proj=1 重取
        if (req.Api == ApiType.Tv && !req.IsBangumi && PlayUrlResponse.NeedsTvProjection(result.RawResponse))
        {
            LogDebug("TV 竖屏稿件不带 is_proj 只下发 480P，带 is_proj=1 重取");
            result.RawResponse = await PlayUrlClient.FetchAsync(req, effectiveQn, projection: true, ct: ct);
        }

        // playurl 响应可达数百 KB 且 INTL 通道的请求 query 携带凭据：只打头部并经脱敏
        // 全量数据由 --debug 的 debug_*.json 写盘（与 HTTPUtil.TruncateForLog 同一约定）
        LogDebug("PlayUrl 响应（截断）：{0}", HTTPUtil.TruncateForLog(result.RawResponse));

        // INTL 双次请求（prefer_code_type 0/1 各一次）合并轨道；任一次缺 stream_list 即放弃 intl 通道
        // 保留已收集轨道并交回通用 dash/durl 通道解析（等价点 B：勿当作 bug 顺手"修"掉）
        if (await TryCollectIntlAsync(result, req, qn, ct))
        {
            return result;
        }

        // 主响应（UGC / 番剧 v2 / 课程 v2 / TV）解析收集；INTL 与 APP 已在上方提前返回
        var collected = CollectFromResponse(result, req, result.RawResponse);

        // WEB 番剧 / 课程 v2 未解析到任何轨道时回退 v1 接口再取一次：
        // 部分内容 v2 被播放端判定拒绝下发而 v1 仍返回完整流；触发只看「无任何轨道」，不解读拒绝原因
        if (!collected && req.Api == ApiType.Web && req.IsBangumi)
        {
            var legacyJson = await PlayUrlClient.FetchLegacyAsync(req, effectiveQn, ct);
            LogDebug("v1 回退响应（截断）：{0}", HTTPUtil.TruncateForLog(legacyJson));
            if (CollectFromResponse(result, req, legacyJson))
            {
                result.RawResponse = legacyJson;
                collected = true;
            }
        }

        // play_check 表达「当前身份能拿到多少内容」：回退同样没拿到轨道才判，
        // 否则 v2 的拒绝原因会让还能出流的 v1 回退失效
        if (!collected)
        {
            using var doc = JsonDocument.Parse(result.RawResponse);
            PlayUrlResponse.ThrowIfPlayRestricted(doc.RootElement);
        }

        return result;
    }

    // 单个 playurl 响应的解析收口：code 校验、风控判定、试看判定、轨道收集与章节追加
    // 返回是否解析到任何轨道；调用时 result 内尚无轨道
    private static bool CollectFromResponse(ParsedResult result, PlayUrlRequest req, string json)
    {
        using var doc = JsonDocument.Parse(json);
        // playurl 非 0 code（-400/-404/-352 等）意味着拉流失败：直接抛可读错误
        // 否则会静默落到根节点解析出空轨道，下游只报一句晦涩的「解析此分 P 失败」
        var (code, message) = ReadApiError(doc.RootElement);
        if (code != 0)
        {
            throw new InvalidOperationException(code == -352
                ? $"播放信息被风控拦截（code={code}）：{message}，请稍后重试或补充已登录的 Cookie"
                : $"获取播放信息失败（code={code}）：{message}");
        }

        // 人机验证风控：code=0、数据合法，但只有 v_voucher 凭据而无 dash/durl
        // 抛出可读错误才能进入 PageDownload 的解析重试并按退避节奏重来，而不是静默产出空轨道
        // 仅在尚未收到任何轨道时判：INTL 的 prefer_code_type=1 重发若被风控，首轮轨道仍可用
        if (result.VideoTracks.Count == 0 && result.AudioTracks.Count == 0)
        {
            PlayUrlResponse.ThrowIfRiskControlled(doc.RootElement);
        }

        var nodeName = PlayUrlResponse.ResolveDataNodeName(doc.RootElement);
        var root = PlayUrlResponse.GetRootNode(doc.RootElement, nodeName);

        // 试看判定：payload 明示 is_preview=1 即仅含试看片段，明确报错而非把试看当正片落盘
        if (PlayUrlResponse.IsPreview(root))
        {
            throw new PreviewOnlyException("该内容当前仅返回试看片段（未登录或权限不足），已中止下载；请登录具有观看权限的账号后重试");
        }

        if (HasObject(root, "dash"))
        {
            DashTrackReader.Collect(result, root, req.Api == ApiType.Tv);
            if (DashTrackReader.DeclaredButMissing(root, result, Config.AiRepairQn))
            {
                LogWarn("该视频存在「智能修复」画质，当前账号非大会员无法获取");
            }

            // 单次 MaxQn 请求的降级盲区：dash 响应却收集不到任何音轨，多半是限流/风控降级
            if (result.AudioTracks.Count == 0)
            {
                LogWarn("拉流响应异常：未解析到任何音轨（可能被限流或风控降级），可稍后重试");
            }
        }
        else if (TryGetArray(root, "durl", out _))
        {
            // FLV 强制最高清晰度（自动档已按 MaxQn 请求）
            FlvTrackReader.Collect(result, root);
        }

        if (req.IsEpisode)
        {
            AppendBangumiViewPoints(result, root);
        }

        return result.VideoTracks.Count != 0 || result.AudioTracks.Count != 0;
    }

    // INTL 两次请求合并：首响应用 prefer_code_type=0，成功收集后再以 prefer_code_type=1 请求并合并
    // 任一次缺 stream_list 返回 false，把响应体交回通用 dash/durl 通道（等价点 B）
    private static async Task<bool> TryCollectIntlAsync(ParsedResult result, PlayUrlRequest req, string qn, CancellationToken ct)
    {
        if (!TryCollectIntlTracks(result))
        {
            return false;
        }

        result.RawResponse = await PlayUrlClient.FetchIntlAsync(req, qn, "1", ct);
        return TryCollectIntlTracks(result);
    }

    private static bool TryCollectIntlTracks(ParsedResult result)
    {
        using var doc = JsonDocument.Parse(result.RawResponse);
        if (!IntlTrackReader.TryGetVideoInfo(doc.RootElement, out var videoInfo))
        {
            return false;
        }

        IntlTrackReader.Collect(result, videoInfo);
        return true;
    }

    private static void AppendBangumiViewPoints(ParsedResult parsedResult, JsonElement root)
    {
        if (root.ValueKind != JsonValueKind.Object || !root.TryGetProperty("clip_info_list", out var clipList))
        {
            return;
        }

        ViewPointUtil.Append(parsedResult, clipList.EnumerateArray( ).Select(clip => new ViewPoint( )
        {
            // toastText / start / end 任一缺失都跳过该条：接口字段变更不该让整个分 P 解析失败
            Title = clip.TryGetProperty("toastText", out var toast) ? toast.ToString( ).Replace("即将跳过", "") : "",
            Start = clip.TryGetProperty("start", out var start) ? start.GetInt32( ) : 0,
            End = clip.TryGetProperty("end", out var end) ? end.GetInt32( ) : 0
        }));
    }
}
