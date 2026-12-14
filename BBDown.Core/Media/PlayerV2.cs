using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;

using BBDown.Core.Entity;
using BBDown.Core.Util;

using static BBDown.Core.Logger;
using static BBDown.Core.Util.HTTPUtil;
using static BBDown.Core.Util.JsonUtil;

namespace BBDown.Core.Media;

/// <summary>
/// x/player/wbi/v2 的解析结果：章节点、充电专属稿件标记与字幕清单
/// <see cref="Subtitles"/> 为 null 表示响应里没有字幕节点（无法判断），空列表表示接口明确没有字幕
/// </summary>
public readonly record struct PlayerMeta(
    List<ViewPoint> Points,
    bool UpowerExclusive,
    string UpowerTitle,
    List<PlayerSubtitleRef>? Subtitles)
{
    /// <summary>
    /// 空结果：无分段、非充电专属、无字幕
    /// </summary>
    public static PlayerMeta Empty => new([], false, "", null);
}

/// <summary>
/// x/player/wbi/v2 的唯一取数与解析点：章节、充电专属标记与字幕清单在同一份响应里
/// </summary>
internal static class PlayerV2
{
    public static async Task<PlayerMeta> FetchAsync(string cid, string aid, AppConfig cfg, CancellationToken ct = default)
    {
        try
        {
            var api = $"{BiliApi.PlayerWbiV2}?{SignUtil.WbiSignNow($"aid={aid}&cid={cid}", cfg)}";
            return Parse(await GetWebSourceAsync(api, cfg, ct: ct));
        }
        catch (Exception ex) when (!(ex is OperationCanceledException && ct.IsCancellationRequested))
        {
            LogDebug("解析播放器信息失败：{0}", ex.Message);
            return PlayerMeta.Empty;
        }
    }

    internal static PlayerMeta Parse(string json)
    {
        using var document = JsonDocument.Parse(json);
        if (!TryGetObject(document.RootElement, "data", out var data))
        {
            return PlayerMeta.Empty;
        }

        List<ViewPoint> points = [];
        if (TryGetArray(data, "view_points", out var viewPoints))
        {
            foreach (var point in viewPoints.EnumerateArray( ))
            {
                // from/to 逐字段取值：任一字段异常就整段抛出，会被上层吞成 Empty，
                // Empty 的 is_upower_exclusive=false 会让充电试看片段被当成完整视频并写入归档。
                // 数字与数字串都接受（接口两种形式都出现过），其余一律跳过该章节
                if (point.TryGetProperty("content", out var content) && content.ValueKind == JsonValueKind.String
                    && TryReadSeconds(point, "from", out var start)
                    && TryReadSeconds(point, "to", out var end))
                {
                    points.Add(new ViewPoint( )
                    {
                        Title = content.GetString( )!,
                        Start = start,
                        End = end,
                    });
                }
                else
                {
                    LogDebug("章节字段缺失或类型异常，跳过该章节");
                }
            }
        }

        var exclusive = data.TryGetProperty("is_upower_exclusive", out var ex) && ex.ValueKind == JsonValueKind.True;
        var title = "";
        if (TryGetObject(data, "elec_high_level", out var elec)
            && elec.TryGetProperty("title", out var titleElement)
            && titleElement.ValueKind == JsonValueKind.String)
        {
            title = titleElement.GetString( ) ?? "";
        }

        return new PlayerMeta(points, exclusive, title, ReadSubtitles(data));
    }

    // 字幕节点缺失或结构异常返回 null，由调用方决定是否改走其它接口
    private static List<PlayerSubtitleRef>? ReadSubtitles(JsonElement data)
    {
        if (!TryGetObject(data, "subtitle", out var subtitle) || !TryGetArray(subtitle, "subtitles", out var list))
        {
            return null;
        }

        List<PlayerSubtitleRef> subtitles = [];
        foreach (var item in list.EnumerateArray( ))
        {
            var lan = ReadStr(item, "lan");
            var url = ReadStr(item, "subtitle_url");
            // 空地址的条目无法下载（AI 字幕常见），不计入清单
            if (lan.Length == 0 || url.Length == 0)
            {
                continue;
            }

            subtitles.Add(new PlayerSubtitleRef(lan, url));
        }

        return subtitles;
    }

    // from/to 取整秒：接口可能下发 JSON 数字或数字串（两者都出现过），其余一律判失败，由调用方跳过该章节
    private static bool TryReadSeconds(JsonElement point, string name, out int seconds)
    {
        seconds = 0;
        if (!point.TryGetProperty(name, out var value))
        {
            return false;
        }

        return value.ValueKind switch
        {
            JsonValueKind.Number => value.TryGetInt32(out seconds),
            JsonValueKind.String => int.TryParse(value.GetString( ), NumberStyles.Integer, CultureInfo.InvariantCulture, out seconds),
            _ => false,
        };
    }
}
