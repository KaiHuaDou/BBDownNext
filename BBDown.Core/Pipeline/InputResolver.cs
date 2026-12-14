using System;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;

using BBDown.Core.Util;

using static BBDown.Core.ResourceId;
using static BBDown.Core.Util.HTTPUtil;
using static BBDown.Core.Util.Utils;

namespace BBDown.Core.Pipeline;

/// <summary>
/// 把用户输入（URL / av / BV / ep / ss / 合集 / 系列 / 收藏 / 空间等）解析为内部统一的 <see cref="ResourceId"/>
/// 形式分发（TryDispatch，见 InputResolver.Dispatch.cs）、URL / 简写解析与触网换算（见 InputResolver.Fetch.cs）拆为三个 partial 文件
/// </summary>
public static partial class InputResolver
{
    /// <summary>
    /// 把输入解析为资源标识；短链先展开
    /// </summary>
    /// <param name="input">地址或编号</param>
    /// <param name="cfg">凭据与 host 配置</param>
    /// <param name="ct">取消令牌</param>
    public static async Task<ResourceId> ResolveIdAsync(string input, Core.AppConfig cfg, CancellationToken ct = default)
    {
        var id = input.StartsWith("http")
            ? await ResolveUrlAsync(input, cfg, ct)
            : await ResolveShorthandAsync(input, cfg, ct);
        return await FixAvidAsync(id, ct);
    }

    // URL 解析瀑布按形式分组：视频稿件（av / bv / watchlater / cheese）→ 番剧快路径（ep / ss 正则）→
    // 合集系列与个人空间 → 番剧其余形式（ep_id query / intl / md / 回落抓取）
    // 各组内部判定顺序固定，组间靠「不匹配返回 null 继续下一组」衔接
    private static async Task<ResourceId> ResolveUrlAsync(string input, Core.AppConfig cfg, CancellationToken ct = default)
    {
        if (input.Contains("b23.tv"))
        {
            var tmp = await GetWebLocationAsync(input, ct);
            if (tmp == input)
            {
                // 短链未展开（并非循环重定向）：展开失败，给出明确错误而非误报"无限重定向"
                throw new InvalidOperationException($"短链展开失败，未能解析出目标地址：{input}");
            }

            input = tmp;
        }

        // 直播 / 专栏 / 集合（文集、空间图文 / 音频 / 动态）为独立链路（不经 ResourceId 的 fetcher 分发）
        // 在此识别并打标；视频形式返回 false 继续走通用解析
        if (TryDispatch(input, out var directId))
        {
            return directId;
        }

        return TryResolveVideoPageUrl(input)
               ?? await TryResolveBangumiQuickUrlAsync(input, cfg, ct)
               ?? TryResolveCollectionOrSpaceUrl(input)
               ?? await ResolveBangumiUrlAsync(input, cfg, ct);
    }

    // 视频稿件页形式。不匹配返回 null 交下一组
    private static ResourceId? TryResolveVideoPageUrl(string input)
    {
        // 前缀检查防误匹配（sav123 之类含 av+ 数字的串），正则 Success 防 Match 失败后取空组抛 FormatException
        if (input.Contains("video/av") && AvRegex( ).Match(input) is { Success: true } avMatch)
        {
            return new Av(long.Parse(avMatch.Groups[1].Value));
        }

        if (input.Contains("video/bv", StringComparison.OrdinalIgnoreCase) && BVRegex( ).Match(input) is { Success: true } bvMatch)
        {
            return new Av(BilibiliBvConverter.Decode(bvMatch.Groups[1].Value));
        }

        // 稍后再看页：/watchlater/、/watchlater/#/list、/list/watchlater、/?page=WatchLater 等形式
        // 分享链接携带 bvid/oid 参数指向单个视频时只下载该视频（bvid 优先，本地解码），否则按整个列表处理
        if (IsWatchLaterUrl(input))
        {
            var bvid = GetQueryString("bvid", input);
            if (bvid.Length > 0)
            {
                var watchlaterMatch = BVRegex( ).Match(bvid);
                if (!watchlaterMatch.Success)
                {
                    throw new InvalidOperationException($"watchlater 链接的 bvid 参数无效：{bvid}");
                }

                return new Av(BilibiliBvConverter.Decode(watchlaterMatch.Groups[1].Value));
            }

            var oid = GetQueryString("oid", input);
            return long.TryParse(oid, out var oidValue) ? new Av(oidValue) : new WatchLater( );
        }

        if (input.Contains("/cheese/"))
        {
            return ResolveCheese(input);
        }

        return null;
    }

    // 稍后再看页限 www.bilibili.com 域：GUI 与 WebUI 的预检都只认该域，
    // 执行侧不限就会把 evil.com/watchlater 这类地址也拉成「稍后再看列表」，两边宽窄不一致
    private static bool IsWatchLaterUrl(string input)
    {
        if (!Uri.TryCreate(input, UriKind.Absolute, out var uri)
            || !uri.Host.Equals("www.bilibili.com", StringComparison.OrdinalIgnoreCase))
        {
            return false;
        }

        return uri.AbsolutePath.StartsWith("/watchlater", StringComparison.OrdinalIgnoreCase)
            || uri.AbsolutePath.StartsWith("/list/watchlater", StringComparison.OrdinalIgnoreCase)
            || GetQueryString("page", uri.Query).Equals("watchlater", StringComparison.OrdinalIgnoreCase);
    }

    // 番剧快路径：ep / ss 正则。ss 需要一次网络请求归一化季号，故带 cfg / ct
    private static async Task<ResourceId?> TryResolveBangumiQuickUrlAsync(string input, Core.AppConfig cfg, CancellationToken ct)
    {
        if (EpRegex( ).Match(input) is { Success: true } epMatch)
        {
            return new Ep(long.Parse(epMatch.Groups[1].Value));
        }

        if (SsRegex( ).Match(input) is { Success: true } ssMatch)
        {
            return new Season(await GetSeasonIdBySSAsync(ssMatch.Groups[1].Value, cfg, ct));
        }

        return null;
    }

    // 合集 / 系列分享链接与个人空间形式。不匹配返回 null 交下一组
    private static ResourceId? TryResolveCollectionOrSpaceUrl(string input)
    {
        if (input.Contains("/medialist/") && input.Contains("business_id=") && input.Contains("business=space_collection")) // 列表类型是合集
        {
            return new MediaList(RequireQueryLong(input, "business_id", "无法从合集链接解析出 business_id"));
        }

        if (input.Contains("/medialist/") && input.Contains("business_id=") && input.Contains("business=space_series")) // 列表类型是系列
        {
            return new Series(RequireQueryLong(input, "business_id", "无法从合集链接解析出 business_id"));
        }

        // 老版合集分享链接（medialist/play/mlXXX、medialist/detail/mlXXX），ml 号即 biz_id
        if (MedialistMlRegex( ).Match(input) is { Success: true } mlMatch)
        {
            return new MediaList(long.Parse(mlMatch.Groups[1].Value));
        }

        if (input.Contains("/channel/collectiondetail") && input.Contains("sid="))
        {
            return new MediaList(RequireQueryLong(input, "sid", "无法从合集链接解析出 sid"));
        }

        if (input.Contains("/channel/seriesdetail") && input.Contains("sid="))
        {
            return new Series(RequireQueryLong(input, "sid", "无法从合集链接解析出 sid"));
        }

        if (input.Contains("/space.bilibili.com/") && input.Contains("/lists/"))
        {
            return ResolveSpaceList(input);
        }

        if (input.Contains("/space.bilibili.com/") && input.Contains("/favlist"))
        {
            var fid = GetQueryString("fid", input);
            var uidMatch = UidRegex( ).Match(input);
            if (!uidMatch.Success)
            {
                throw new InvalidOperationException($"无法从空间链接解析出 UID：{input}");
            }

            return new Fav(long.TryParse(fid, out var fidL) ? fidL : 0, long.Parse(uidMatch.Groups[1].Value));
        }

        if (input.Contains("/space.bilibili.com/"))
        {
            // 空间首页 / /upload/video / /video?tid=0 等子路径统一按「该 UP 全部投稿」处理
            var uidMatch = UidRegex( ).Match(input);
            if (!uidMatch.Success)
            {
                throw new InvalidOperationException($"无法从空间链接解析出 UID：{input}");
            }

            return new Space(long.Parse(uidMatch.Groups[1].Value));
        }

        return null;
    }

    // 番剧其余形式：ep_id query、intl ep、md（均可能触网），最后回落从页面源码抓首集
    private static async Task<ResourceId> ResolveBangumiUrlAsync(string input, Core.AppConfig cfg, CancellationToken ct)
    {
        if (long.TryParse(GetQueryString("ep_id", input), out var queryEpId))
        {
            return new Ep(queryEpId);
        }

        if (GlobalEpRegex( ).Match(input) is { Success: true } globalEp)
        {
            return new Ep(long.Parse(globalEp.Groups[1].Value));
        }

        if (BangumiMdRegex( ).Match(input) is { Success: true } md)
        {
            return new Season(await GetSeasonIdByMDAsync(md.Groups[1].Value, cfg, ct));
        }

        return new Ep(await ScrapeFirstEpIdAsync(input, cfg, ct));
    }

    private static async Task<ResourceId> ResolveShorthandAsync(string input, Core.AppConfig cfg, CancellationToken ct = default)
    {
        if (input.Equals("watchlater", StringComparison.OrdinalIgnoreCase))
        {
            return new WatchLater( );
        }

        // BV 号固定以 BV1 开头（BV2 等不以 1 开头的都不算 BV 号）；切片按 IdPrefix.Bv（"BV1"，长度 3）去掉前缀取主体
        // 短输入（如裸 "bv"）直接切片会越界，先校验长度；不足 9 位由 Decode 抛可读的长度错误
        if (input.StartsWith("bv1", StringComparison.OrdinalIgnoreCase) && input.Length > IdPrefix.Bv.Length)
        {
            return new Av(BilibiliBvConverter.Decode(input[IdPrefix.Bv.Length..]));
        }

        if (input.StartsWith(IdPrefix.Av, StringComparison.OrdinalIgnoreCase)
            && long.TryParse(input[IdPrefix.Av.Length..], out var avId))
        {
            return new Av(avId);
        }

        if (input.StartsWith(IdPrefix.CheeseSlash)) // ^cheese/(ep|ss)\d+ 格式
        {
            return ResolveCheese(input);
        }

        if (input.StartsWith(IdPrefix.Ep) && long.TryParse(input[IdPrefix.Ep.Length..], out var epId))
        {
            return new Ep(epId);
        }

        if (input.StartsWith(IdPrefix.Ss) && input[IdPrefix.Ss.Length..] is { Length: > 0 } ssId && ssId.All(char.IsDigit))
        {
            return new Season(await GetSeasonIdBySSAsync(ssId, cfg, ct));
        }

        if (MdRegex( ).Match(input) is { Success: true } mdMatch)
        {
            return new Season(await GetSeasonIdByMDAsync(mdMatch.Groups[1].Value, cfg, ct));
        }

        // space402787936：显式空间简写（先判 space 再判裸数字，避免裸数字分支误吞）
        if (input.StartsWith("space", StringComparison.OrdinalIgnoreCase) && input["space".Length..] is { Length: > 0 } spaceRest && spaceRest.All(char.IsDigit))
        {
            return new Space(long.Parse(spaceRest));
        }

        // 直播 / 专栏 / 集合简写（live123 / cv123 / opus123 / rl75249 / spaceOpus213741 等）
        // 与 URL 形式同一识别器，serve 受理与 CLI 分流处理一致
        if (TryDispatch(input, out var directId))
        {
            return directId;
        }

        // 裸数字按 av 号识别；若该 av 实际被重定向到番剧播放页，FixAvidAsync 会探测并转 Ep
        if (input.Length > 0 && input.All(char.IsDigit))
        {
            return new Av(long.Parse(input));
        }

        // 不用 paramName 形参：AOT 下资源键 Arg_ParamName_Name 解析失败会把键名原样拼进消息
        throw new ArgumentException($"输入有误：{input}");
    }

    // 课程（cheese）解析：纯字符串，不触网
    // ep 形式直接取 ep_id；ss 形式保留 season_id，交由 CheeseInfoFetcher 按 season_id 直接拉取整季
    // 避免先请求接口取首集 ep_id 再请求拉整季的冗余往返
    private static ResourceId ResolveCheese(string input)
    {
        if (input.Contains("/ss"))
        {
            return new CheeseSeason(RequireCheeseSsId(input));
        }

        if (input.Contains("/ep"))
        {
            return new CheeseEp(RequireCheeseEpId(input));
        }

        throw new InvalidOperationException($"课程链接需带 ep 或 ss 号：{input}");
    }

    private static long RequireCheeseEpId(string input)
    {
        var m = EpRegex( ).Match(input);
        if (!m.Success)
        {
            throw new InvalidOperationException($"无法从课程链接解析出 ep_id：{input}");
        }

        return long.Parse(m.Groups[1].Value);
    }

    private static long RequireCheeseSsId(string input)
    {
        var m = SsRegex( ).Match(input);
        if (!m.Success)
        {
            throw new InvalidOperationException($"无法从课程链接解析出 season_id：{input}");
        }

        return long.Parse(m.Groups[1].Value);
    }

    // 新版个人空间合集/系列链接
    //   合集：https://space.bilibili.com/392959666/lists/1560264?type=season
    //   系列：https://space.bilibili.com/392959666/lists/1560264?type=series
    private static ResourceId ResolveSpaceList(string input)
    {
        // path 最后一个 / 后到 ? 前即为 sid；TrimEnd('/') 容忍 lists/{sid}/ 尾斜杠
        var path = input.Split('?', '#')[0].TrimEnd('/');
        var sid = path[(path.LastIndexOf('/') + 1)..];
        if (!long.TryParse(sid, out var sidValue))
        {
            throw new InvalidOperationException($"无法从合集链接解析出 sid：{input}");
        }

        var type = GetQueryString("type", input);
        // 未知类型按合集处理，至少不会识别失败
        return type.Equals("series", StringComparison.OrdinalIgnoreCase)
            ? new Series(sidValue)
            : new MediaList(sidValue);
    }

    // query 参数值解析失败（缺失 / 非数字）时给可读错误，避免 long.Parse 抛晦涩 FormatException
    private static long RequireQueryLong(string input, string name, string message)
    {
        var value = GetQueryString(name, input);
        if (!long.TryParse(value, out var result))
        {
            throw new InvalidOperationException($"{message}：{input}");
        }

        return result;
    }

    [GeneratedRegex("av(\\d+)")]
    private static partial Regex AvRegex( );
    [GeneratedRegex("[Bb][Vv]1(\\w+)")]
    private static partial Regex BVRegex( );
    [GeneratedRegex("/ep(\\d+)")]
    private static partial Regex EpRegex( );
    [GeneratedRegex("/ss(\\d+)")]
    private static partial Regex SsRegex( );
    [GeneratedRegex(@"space\.bilibili\.com/(\d+)")]
    private static partial Regex UidRegex( );
    [GeneratedRegex(@"\.bilibili\.tv\/\w+\/play\/\d+\/(\d+)")]
    private static partial Regex GlobalEpRegex( );
    [GeneratedRegex("bangumi/media/md(\\d+)")]
    private static partial Regex BangumiMdRegex( );
    [GeneratedRegex("md(\\d+)")]
    private static partial Regex MdRegex( );
    [GeneratedRegex(@"medialist/(?:play|detail)/ml(\d+)", RegexOptions.IgnoreCase)]
    private static partial Regex MedialistMlRegex( );
}
