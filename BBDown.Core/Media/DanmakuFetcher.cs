using System;
using System.Collections.Generic;
using System.Globalization;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;

using BBDown.Core.Protobuf;
using BBDown.Core.Util;

using Google.Protobuf;

using static BBDown.Core.Logger;

namespace BBDown.Core.Media;

/// <summary>
/// 分段弹幕取数：每 360 秒一段请求 DmSegMobile，合并为与采样 XML 同构的条目
/// 空白段与越界段由服务端以 grpc-status 2 / -304 返回，按「该段无内容」跳过，不视为失败
/// </summary>
internal static class DanmakuFetcher
{
    private const int SegmentSeconds = 360;

    // 单段响应可达 1 MB，四路并发已能占满弱网带宽
    private const int MaxConcurrency = 4;

    // 时长未知（互动视频等）时的探测上限：100 段 = 10 小时
    private const int MaxUnknownSegments = 100;

    private const string EmptySegmentMessage = "-304";

    public static async Task<DanmakuUtil.DanmakuItem[]> FetchAsync(string aid, string cid, int durSeconds, AppConfig cfg, CancellationToken ct = default)
    {
        if (!long.TryParse(cid, NumberStyles.None, CultureInfo.InvariantCulture, out var oid) || oid <= 0)
        {
            throw new InvalidOperationException($"cid 无效，无法请求分段弹幕：{cid}");
        }

        var pid = long.TryParse(aid, NumberStyles.None, CultureInfo.InvariantCulture, out var parsedAid) ? parsedAid : 0;
        var segments = SegmentCount(durSeconds);
        var headers = BiliHeaders.GetGrpcHeaders(cfg, BiliApi.GrpcDmSegMobile);
        var items = new List<DanmakuUtil.DanmakuItem>( );

        for (var start = 1; start <= segments; start += MaxConcurrency)
        {
            ct.ThrowIfCancellationRequested( );
            var count = Math.Min(MaxConcurrency, segments - start + 1);
            var batch = new Task<DanmakuElem[]>[count];
            for (var offset = 0; offset < count; offset++)
            {
                batch[offset] = FetchSegmentAsync(headers, pid, oid, start + offset, ct);
            }

            var replies = await Task.WhenAll(batch);
            var any = false;
            foreach (var elems in replies)
            {
                foreach (var elem in elems)
                {
                    any = true;
                    items.Add(ToItem(elem));
                }
            }

            LogDebug("分段弹幕 {0}-{1} 段：累计 {2} 条", start, start + count - 1, items.Count);
            // 时长未知时算不出末段，整批为空即认为已越过稿件时长
            if (!any && durSeconds <= 0)
            {
                break;
            }
        }

        Log($"分段接口返回 {items.Count} 条弹幕");
        return [.. items];
    }

    // 已知时长按 360 秒向上取整；未知时按上限探测
    internal static int SegmentCount(int durSeconds)
    {
        return durSeconds > 0 ? (durSeconds + SegmentSeconds - 1) / SegmentSeconds : MaxUnknownSegments;
    }

    // 空白段与越界段以 grpc-status 2 / -304 返回；全篇无弹幕的稿件则是 status 0 + 空响应体，走 Ok 分支
    internal static bool IsEmptySegment(string? status, string? message)
    {
        return status == "2" && message == EmptySegmentMessage;
    }

    // 进度是毫秒而 XML 是秒，必须用不变文化格式化小数点——DanmakuItem 按 InvariantCulture 反向解析
    internal static DanmakuUtil.DanmakuItem ToItem(DanmakuElem elem)
    {
        string[] attrs =
        [
            (elem.Progress / 1000.0).ToString("0.###", CultureInfo.InvariantCulture),
            elem.Mode.ToString(CultureInfo.InvariantCulture),
            elem.Fontsize.ToString(CultureInfo.InvariantCulture),
            elem.Color.ToString(CultureInfo.InvariantCulture),
            elem.Ctime.ToString(CultureInfo.InvariantCulture),
            elem.Pool.ToString(CultureInfo.InvariantCulture),
            elem.MidHash,
            string.IsNullOrEmpty(elem.IdStr) ? elem.Id.ToString(CultureInfo.InvariantCulture) : elem.IdStr,
        ];
        return new DanmakuUtil.DanmakuItem(attrs, elem.Content);
    }

    private static async Task<DanmakuElem[]> FetchSegmentAsync(Dictionary<string, string> headers, long pid, long oid, int index, CancellationToken ct)
    {
        var request = new DmSegMobileReq { Oid = oid, Type = 1, SegmentIndex = index };
        if (pid > 0)
        {
            request.Pid = pid;
        }

        var payload = GrpcUtil.PackMessage(request.ToByteArray( ));
        var reply = await HTTPUtil.PostGrpcAsync(BiliApi.GrpcDmSegMobile, payload, headers, ct);
        if (reply.Ok)
        {
            return reply.Frame.Length == 0
                ? []
                : [.. DmSegMobileReply.Parser.ParseFrom(GrpcUtil.ReadMessage(reply.Frame)).Elems];
        }

        if (IsEmptySegment(reply.Status, reply.Message))
        {
            return [];
        }

        throw new HttpRequestException($"第 {index} 段弹幕请求失败：status={reply.Status} {reply.Message}");
    }
}
