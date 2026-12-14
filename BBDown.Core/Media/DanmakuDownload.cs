using System.IO;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

using BBDown.Core.Download;
using BBDown.Core.Util;

using static BBDown.Core.Logger;

namespace BBDown.Core.Media;

/// <summary>
/// 弹幕产物写出：按内容字符选择来源（d 走采样 XML，D 走分段接口），XML 与 ASS 的写出和清理两种来源共用
/// </summary>
internal static class DanmakuDownload
{
    public static async Task RunAsync(DownloadSession session, string savePath, bool full, CancellationToken ct = default)
    {
        var (_, ctx, pageCtx, _, _, _) = session;
        var p = pageCtx.Page;
        var xmlPath = Path.ChangeExtension(savePath, ".xml");
        var assPath = Path.ChangeExtension(savePath, ".ass");
        var formats = ctx.Run.DownloadDanmakuFormats;

        DanmakuUtil.DanmakuItem[]? danmakus;
        if (full)
        {
            Log("正在逐段下载完整弹幕...");
            danmakus = await DanmakuFetcher.FetchAsync(p.Aid, p.Cid, p.Dur, ctx.Fetch.Cfg, ct);
            if (danmakus.Length != 0 && formats.Contains(DanmakuFormat.Xml))
            {
                CreateParentDirectory(xmlPath);
                await DanmakuUtil.SaveAsXmlAsync(danmakus, xmlPath, ct);
            }
        }
        else
        {
            if (!File.Exists(xmlPath))
            {
                Log("正在下载 XML 弹幕文件...");
                await DownloadSampleXmlAsync(p.Cid, xmlPath, ctx, ct);
            }

            danmakus = File.Exists(xmlPath) ? DanmakuUtil.ParseXml(xmlPath) : null;
        }

        if (danmakus is null)
        {
            if (File.Exists(xmlPath))
            {
                Log("XML 弹幕解析失败");
                File.Delete(xmlPath);
            }
            else
            {
                Log("当前视频没有弹幕");
            }
        }
        else if (danmakus.Length == 0)
        {
            Log("当前视频没有弹幕");
            if (File.Exists(xmlPath))
            {
                File.Delete(xmlPath);
            }
        }
        else if (formats.Contains(DanmakuFormat.Ass))
        {
            Log("正在保存 ASS 弹幕文件...");
            CreateParentDirectory(assPath);
            await DanmakuUtil.SaveAsAssAsync(danmakus, assPath, ct);
        }

        if (!formats.Contains(DanmakuFormat.Xml) && File.Exists(xmlPath))
        {
            File.Delete(xmlPath);
        }
    }

    // 弹幕端点 comment.bilibili.com 无论是否携带 Accept-Encoding 都强制返回 deflate 压缩内容
    //（bilibili-API-collect/docs/danmaku/danmaku_xml.md），必须经带自动解压的 AppHttpClient 获取
    // 通用下载器为媒体流关闭了自动解压，aria2c 亦无解压能力，二者写入的都是压缩原始字节
    // 空响应表示该视频没有弹幕，不写文件
    private static async Task DownloadSampleXmlAsync(string cid, string xmlPath, WorkContext ctx, CancellationToken ct)
    {
        var xml = await HTTPUtil.GetWebSourceAsync($"{BiliApi.DanmakuXml}/{cid}.xml", ctx.Fetch.Cfg, null, ct);
        if (xml.Length == 0)
        {
            return;
        }

        CreateParentDirectory(xmlPath);
        await File.WriteAllTextAsync(xmlPath, xml, Encoding.UTF8, ct);
    }

    private static void CreateParentDirectory(string path)
    {
        var dir = Path.GetDirectoryName(path);
        if (!string.IsNullOrEmpty(dir))
        {
            Directory.CreateDirectory(dir);
        }
    }
}
