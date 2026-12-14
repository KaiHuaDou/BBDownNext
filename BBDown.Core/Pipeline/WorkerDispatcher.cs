using System.Threading;
using System.Threading.Tasks;

using BBDown.Core.Download;
using BBDown.Core.Live;
using BBDown.Core.Workflow;

namespace BBDown.Core.Pipeline;

/// <summary>
/// 资源类型 → 执行器的唯一分发点：CLI（RunApp）、serve（TaskWorker）与 GUI 共用
/// 消除多套分流分支。直播 / 专栏 / 音频 / 集合为独立链路（不构造 WorkContext
/// 不探测 ffmpeg 的链路自行探测），其余（视频 / 列表）走视频下载管道
/// </summary>
public static class WorkerDispatcher
{
    /// <summary>
    /// 按资源类型分发到对应下载链路
    /// </summary>
    /// <param name="id">资源标识</param>
    /// <param name="req">下载请求</param>
    /// <param name="sink">元数据与产物回调</param>
    /// <param name="workflow">宿主交互上下文</param>
    /// <param name="ct">取消令牌</param>
    public static async Task RunAsync(ResourceId id, DownloadRequest req, PipelineSink sink, ChannelWorkflowContext? workflow, CancellationToken ct = default)
    {
        switch (id)
        {
            case ResourceId.LiveRoom room:
                await LiveDownload.RunAsync(req, new LiveTarget(room.RoomId.ToString( )), sink, ct);
                break;
            case ResourceId.OpusArticle:
                await OpusDownload.RunAsync(req, sink, ct);
                break;
            case ResourceId.ReadList rl:
                await ReadListDownload.RunAsync(rl.RlId, req, sink, ct);
                break;
            case ResourceId.SpaceOpus so:
                await SpaceOpusDownload.RunAsync(so.Mid, req, sink, ct);
                break;
            case ResourceId.SpaceDynamic sd:
                // 空间动态页全类型分发（图文 / 视频 / 转发）；视频项复用视频管道，事件流经 workflow 透传
                await SpaceDynamicDownload.RunAsync(sd.Mid, req, sink, workflow, ct);
                break;
            case ResourceId.SpaceAudio sa:
                await SpaceAudioDownload.RunAsync(sa.Mid, req, sink, ct);
                break;
            case ResourceId.Audio au:
                await AudioDownload.RunAsync(au.AuId, req, sink, ct);
                break;
            default:
                // workflow 仅对视频管道有意义（serve 的事件流上下文），非视频域不传
                await DownloadPipeline.RunAsync(req, sink, workflow, ct);
                break;
        }
    }
}
