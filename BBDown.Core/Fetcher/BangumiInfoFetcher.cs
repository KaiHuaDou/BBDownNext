using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;

using BBDown.Core.Entity;

using static BBDown.Core.ResourceId;
using static BBDown.Core.Util.HTTPUtil;
using static BBDown.Core.Util.JsonUtil;

namespace BBDown.Core.Fetcher;

internal static class BangumiInfoFetcher
{
    // ep 形式按 ep_id 拉单集并定位「当前选择第几集」；season 形式（md/ss/整季输入）按 season_id 拉整季正片
    public static async Task<VInfo> FetchAsync(Ep ep, AppConfig cfg, CancellationToken ct = default)
    {
        return await FetchCoreAsync($"https://{cfg.EpHost}{BiliApi.SeasonPgcPath}?ep_id={ep.EpId}", ep.EpId.ToString( ), locate: true, cfg, ct);
    }

    public static async Task<VInfo> FetchAsync(Season season, AppConfig cfg, CancellationToken ct = default)
    {
        return await FetchCoreAsync($"https://{cfg.EpHost}{BiliApi.SeasonPgcPath}?season_id={season.SeasonId}", "", locate: false, cfg, ct);
    }

    // locate=true 为单集形式：目标 ep 可能不在主 episodes 而在 section（番外/花絮），需扫描定位
    // 单集形式缺 result 抛 BangumiNotFoundException 以触发课程回退；整季形式不回退，避免误命中 id 空间稠密、毫不相关的课程
    private static async Task<VInfo> FetchCoreAsync(string api, string locateEpId, bool locate, AppConfig cfg, CancellationToken ct)
    {
        var json = await GetWebSourceAsync(api, cfg, null, ct);
        using var infoJson = JsonDocument.Parse(json);
        if (!infoJson.RootElement.TryGetProperty("result", out var result))
        {
            if (locate)
            {
                throw new BangumiNotFoundException($"未找到 EP/SS 对应的番剧信息：ep_id={locateEpId}");
            }

            var (code, message) = ReadApiError(infoJson.RootElement);
            throw new InvalidOperationException($"获取番剧信息失败 (code={code})：{message}");

        }

        // publish / cover 等字段为 null 或缺失时按缺失处理：链式 GetProperty 会抛含糊异常中断整个信息获取
        var cover = ReadText(result, "cover");
        var title = ReadText(result, "title");
        var desc = ReadText(result, "evaluate");
        var pubTimeStr = TryGetObject(result, "publish", out var publish) ? ReadStr(publish, "pub_time") : "";
        // 服务端格式固定为公历 yyyy-MM-dd HH:mm:ss，必须用 InvariantCulture：CurrentCulture 在非公历默认历法
        // locale（fa-IR / ar-SA 等）下解析失败，番剧发布时间会中断整个信息获取
        var pubTime = string.IsNullOrEmpty(pubTimeStr) ? 0 : DateTimeOffset.ParseExact(pubTimeStr, "yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture).ToUnixTimeSeconds( );
        TryGetArray(result, "episodes", out var pages);

        // 整季形式无需定位，跳过 section 扫描
        if (locate && !ContainsEpisode(pages, locateEpId) && TryGetArray(result, "section", out var sections))
        {
            foreach (var section in sections.EnumerateArray( ))
            {
                if (TryGetArray(section, "episodes", out var sectionEpisodes) && ContainsEpisode(sectionEpisodes, locateEpId))
                {
                    title += "[" + ReadStr(section, "title") + "]";
                    pages = sectionEpisodes;
                    break;
                }
            }
        }

        var pagesInfo = BuildEpisodePages(pages);
        if (pagesInfo.Count == 0)
        {
            throw new InvalidOperationException("该番剧没有可下载的正片分集。");
        }

        var index = locate ? pagesInfo.Find(p => p.EpId == locateEpId)?.Index.ToString( ) ?? "" : "";

        var info = new VInfo
        {
            Title = title.Trim( ),
            Desc = desc.Trim( ),
            Pic = cover,
            PubTime = pubTime,
            PagesInfo = pagesInfo,
            IsBangumi = true,
            // 完结状态从 season 接口的 is_finish 读取
            IsBangumiEnd = result.TryGetProperty("is_finish", out var f) && f.GetInt32( ) == 1,
            Index = index
        };

        return info;
    }

    // 国内番剧与 INTL 番剧的 episodes 结构一致，共用同一段分集构造
    // 据此假定 bstar 的 duration 亦为毫秒（该接口在国内不可达，未实测）
    internal static List<Page> BuildEpisodePages(JsonElement episodes)
    {
        List<Page> pagesInfo = [];
        var i = 1;
        foreach (var page in EnumerateArrayOrEmpty(episodes))
        {
            //跳过预告
            if (page.TryGetProperty("badge", out var badge) && badge.ToString( ) == "预告")
            {
                continue;
            }

            pagesInfo.Add(new Page
            {
                Index = i++,
                Aid = page.GetProperty("aid").ToString( ),
                Cid = page.GetProperty("cid").ToString( ),
                EpId = page.GetProperty("id").ToString( ),
                Title = (page.GetProperty("title") + " " + page.GetProperty("long_title")).Trim( ),
                Dur = ReadDurationSeconds(page),
                Res = ReadDimension(page),
                PubTime = page.TryGetProperty("pub_time", out var pubTime) ? pubTime.GetInt64( ) : 0,
            });
        }

        return pagesInfo;
    }
}
