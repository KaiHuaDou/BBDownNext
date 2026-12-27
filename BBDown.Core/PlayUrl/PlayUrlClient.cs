using System;
using System.Collections.Generic;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;

using static BBDown.Core.Logger;
using static BBDown.Core.Util.HTTPUtil;
using static BBDown.Core.Util.SignUtil;

namespace BBDown.Core.PlayUrl;

/// <summary>
/// playurl 请求：URL 构造与发送（WEB / TV / INTL / 网页源码解析）
/// 不含任何解析逻辑——拿到的是原始 JSON 字符串，由 <see cref="PlayUrlResponse"/> 与各个 TrackReader 负责导航
/// </summary>
internal static partial class PlayUrlClient
{
    // 查询串取值一律转义：id / token 来自上游 JSON，净化器只挡文件名字符（不含 & = %），
    // 镜像站或 --host 端点返回 "id": "1&fnval=9999" 就能注入任意 playurl 参数
    private static string Esc(string value)
    {
        return Uri.EscapeDataString(value);
    }

    internal static async Task<string> FetchAsync(PlayUrlRequest req, string qn = "0", bool projection = false, CancellationToken ct = default)
    {
        LogDebug("aid={0},Cid={1},epId={2},api={3},qn={4}", req.Aid, req.Cid, req.EpId, req.Api, qn);

        if (req.Api == ApiType.Intl)
        {
            return await FetchIntlAsync(req, qn, "0", ct);
        }

        LogDebug("bangumi={0},cheese={1}", req.IsBangumi, req.IsCheese);

        var api = BuildPrefix(req.Api == ApiType.Tv, req.IsBangumi, req.IsCheese, req.Cfg.TvHost, req.Cfg.Host)
            + (req.Api == ApiType.Tv ? BuildTvQuery(req, qn, projection) : BuildWebQuery(req, qn));

        var webJson = await GetWebSourceAsync(api, req.Cfg, null, ct);
        if (!PlayUrlResponse.IsVipRestricted(webJson))
        {
            return webJson;
        }

        // 大会员专享限制时才从网页源码抠 window.__playinfo__；该路径只适用于番剧/课程（播放页按 ep 构造）
        // UGC 没有 ep_id，拼出 /bangumi/play/ep 只会 404，直接给可读错误而非请求不存在的页面
        if (!req.IsBangumi)
        {
            throw new InvalidOperationException("该视频为大会员专享但无法从网页源码解析（非番剧/课程，缺少 ep 信息）");
        }

        Log("此视频需要大会员，您大概率需要登录一个有大会员的账号才可以下载，尝试从网页源码解析。");
        return await FetchFromWebPageAsync(req, ct);
    }

    // 播放页地址：主机随 --ep-host 走。镜像站用户命中大会员限制时
    // 若回退到硬编码的官方域名会被重定向回可能不可达的官方站，该路径等于失效
    internal static string BuildWebPageUrl(bool cheese, string epId, string epHost)
    {
        var host = epHost == BiliApi.MainHost ? BiliApi.Site : $"https://{epHost}";
        return $"{host}{(cheese ? BiliApi.CheesePlayPath : BiliApi.BangumiPlayPath)}/ep{Esc(epId)}";
    }

    // 大会员专享限制时，改从网页源码抠 window.__playinfo__
    // 与正常 API 路径解耦为独立方法，并按 cheese / 番剧构造正确的播放页地址
    // 匹配失败时抛明确异常 (而非返回空串导致后续 JSON 解析报莫名其妙的错)
    internal static async Task<string> FetchFromWebPageAsync(PlayUrlRequest req, CancellationToken ct = default)
    {
        // 调用方 FetchAsync 已保证仅番剧/课程走此路径（UGC 无 ep_id 会提前抛可读错误）
        // 此处只负责按 ep 构造播放页地址并抠取 window.__playinfo__
        var pageUrl = BuildWebPageUrl(req.IsCheese, req.EpId, req.Cfg.EpHost);
        var webSource = await GetWebSourceAsync(pageUrl, req.Cfg, null, ct);
        var match = PlayerJsonRegex( ).Match(webSource);
        if (!match.Success)
        {
            throw new InvalidOperationException("从网页源码解析播放信息失败");
        }

        return match.Groups[1].Value;
    }

    internal static string BuildPrefix(bool tvApi, bool bangumi, bool cheese, string tvHost, string host)
    {
        var prefix = (tvApi, bangumi) switch
        {
            (true, true) => tvHost + BiliApi.PlayUrlPgcTvPath,
            (true, false) => tvHost + BiliApi.PlayUrlTvPath,
            (false, true) => host + BiliApi.PlayUrlPgcPath,
            (false, false) => host + BiliApi.PlayUrlWebPath
        };
        // 课程（cheese）与番剧共用同一套 playurl 网关，仅域名路径中的 /pgc/ 需替换为 /pugv/
        // 因此直接复用 PGC 的 v2 路径（含 DASH 支持），再整体换域名——并非文档里写的非 v2 端点，属有意设计
        if (cheese)
        {
            prefix = prefix.Replace("/pgc/", "/pugv/");
        }

        return $"https://{prefix}?";
    }

    internal static string BuildTvQuery(PlayUrlRequest req, string qn, bool projection = false)
    {
        StringBuilder query = new( );
        if (req.Cfg.Token.Length != 0)
        {
            query.Append($"access_key={Esc(req.Cfg.Token)}&");
        }

        query.Append($"appkey={BiliApi.TvAppKey}&build=106500&cid={Esc(req.Cid)}&device=android");
        if (req.IsBangumi)
        {
            query.Append($"&ep_id={Esc(req.EpId)}&expire=0");
        }

        // TV 端点实测不提供 qn=100（智能修复），保持 4048 即可；强改 12240 无收益且可能触发风控
        query.Append("&fnval=4048&fnver=0&fourk=1");
        // 普通横屏稿件带 is_proj=1 会取到带平台水印的 tvproj 流；竖屏稿件不带时只发 480P，番剧无收益
        if (!req.IsBangumi && projection)
        {
            query.Append("&is_proj=1");
        }

        query.Append("&mid=0&mobi_app=android_tv_yst");
        query.Append($"&object_id={Esc(req.Aid)}&platform=android&playurl_type=1&qn={qn}&ts={UnixTimestamp( )}");
        return $"{query}&sign={AppSign(query.ToString( ), BiliApi.TvAppSecret)}";
    }

    internal static string BuildWebQuery(PlayUrlRequest req, string qn)
    {
        StringBuilder query = new( );
        var fnval = req.IsBangumi ? Config.FnvalPgc : Config.Fnval;
        query.Append($"support_multi_audio=true&from_client=BROWSER&avid={Esc(req.Aid)}&cid={Esc(req.Cid)}&fnval={fnval}&fnver=0&fourk=1");
        if (req.Cfg.Area.Length != 0)
        {
            if (req.Cfg.Token.Length != 0)
            {
                query.Append($"&access_key={Esc(req.Cfg.Token)}");
            }

            query.Append($"&area={Esc(req.Cfg.Area)}");
        }

        query.Append($"&otype=json&qn={qn}");
        if (req.IsBangumi)
        {
            // 课程（cheese）复用番剧 playurl 参数（module=bangumi&ep_id&session）；pugv 端点会忽略 module，ep_id 为必需
            query.Append($"&module=bangumi&ep_id={Esc(req.EpId)}&session=");
        }

        if (req.Cfg.Cookie.Length == 0)
        {
            // 无 SESSDATA 时 gaia_source 为必要参数（videostream_url.md），缺失可能触发 v_voucher 风控
            query.Append("&try_look=1&gaia_source=pre-load");
        }

        query.Append($"&wts={UnixTimestamp( )}");
        return req.IsBangumi ? query.ToString( ) : WbiSign(query.ToString( ), req.Cfg);
    }

    // v1 番剧 / 课程播放接口：v2 未下发任何轨道时的回退通道（部分内容 v2 被播放端判定拒绝下发，v1 仍返回完整流）
    internal static async Task<string> FetchLegacyAsync(PlayUrlRequest req, string qn, CancellationToken ct = default)
    {
        return await GetWebSourceAsync(BuildLegacyApi(req.IsCheese, req.Cfg.Host) + BuildWebQuery(req, qn), req.Cfg, null, ct);
    }

    // v1 网关地址：课程与番剧共用，仅 /pgc/ 段替换为 /pugv/（与 BuildPrefix 同一约定）
    internal static string BuildLegacyApi(bool cheese, string host)
    {
        var path = cheese ? BiliApi.PlayUrlPgcV1Path.Replace("/pgc/", "/pugv/") : BiliApi.PlayUrlPgcV1Path;
        return $"https://{host}{path}?";
    }

    internal static async Task<string> FetchIntlAsync(PlayUrlRequest req, string qn, string code = "0", CancellationToken ct = default)
    {
        return await GetWebSourceAsync(BuildIntlQuery(req, qn, code), req.Cfg, null, ct);
    }

    internal static string BuildIntlQuery(PlayUrlRequest req, string qn, string code)
    {
        var cfg = req.Cfg;
        var isBiliPlus = cfg.Host != BiliApi.MainHost;
        var api = $"https://{(isBiliPlus ? cfg.Host : BiliApi.IntlWebHost)}{BiliApi.IntlPlayUrlPath}?";

        Dictionary<string, string> parameters = new(StringComparer.Ordinal)
        {
            ["aid"] = req.Aid,
            ["cid"] = req.Cid,
            ["ep_id"] = req.EpId,
            ["platform"] = "android",
            ["prefer_code_type"] = code,
            ["qn"] = qn,
            ["s_locale"] = "zh_SG",
        };
        if (cfg.Token.Length != 0)
        {
            parameters["access_key"] = cfg.Token;
        }

        if (isBiliPlus)
        {
            parameters["appkey"] = BiliApi.BstarAppKey;
            parameters["area"] = cfg.Area.Length == 0 ? "th" : cfg.Area;
            parameters["ts"] = UnixTimestamp( );
        }

        var param = SortedQuery(parameters);
        return api + (isBiliPlus ? $"{param}&sign={AppSign(param, BiliApi.BstarAppSecret)}" : param);
    }

    // 网页源码解析时抠取 window.__playinfo__ 里的 JSON；宿主类为 partial 以放置源生成正则
    [GeneratedRegex("window.__playinfo__=([\\s\\S]*?)<\\/script>")]
    private static partial Regex PlayerJsonRegex( );
}
