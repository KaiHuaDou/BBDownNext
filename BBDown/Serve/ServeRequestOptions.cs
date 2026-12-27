using System.Text.Json;
using System.Text.Json.Serialization;

using BBDown.Core;
using BBDown.Core.Download;
using BBDown.Serve.Tasks;

namespace BBDown.Serve;

/// <summary>
/// serve 模式的任务请求约定（<c>POST /api/v1/tasks</c> 的 JSON 请求体）
/// 它是 <see cref="DownloadRequest"/> 的「客户端可提交的子集」：只包含客户端允许提交的字段
/// 主动排除服务端指定字段（FFmpegPath / Mp4boxPath / Aria2cPath / Aria2cArgs / PostProcessPath / WorkDir /
/// FilePattern / MultiFilePattern / Host / EpHost / TvHost / Cookie / AccessToken / UseAria2c）
/// 进程级全局字段（Debug / UserAgent）与本地配置文件（ConfigFile）——
/// 这样新增一个下载选项时不会自动变成 serve 的可注入点，也不必再维护一份「清零列表」
/// 交互式选项（InteractivePages / InteractiveQuality）经 WebSocket 事件流送达客户端应答，随任务提交
/// 排除字段一律由 serve 启动参数固定，注入见 <see cref="TaskStore.ApplyServeSettings"/>
/// 其中 Host/EpHost/TvHost 与凭据同为服务端指定：host 若由请求体控制会把回落的本机 SESSDATA 导向外部服务器
/// Debug 由启动参数 --debug 在进程启动时写入 Config.DebugLog，不经任务请求
/// </summary>
/// <remarks>
/// 同目录约定类型均为 record，本类是唯一的可变 sealed class：
/// System.Text.Json 反序列化要求属性可写，record 的 init-only 属性无法承接客户端提交的字段
/// </remarks>
internal sealed class ServeRequestOptions
{
    public string Url { get; set; } = default!;
    /// <summary>API 解析通道（web / tv / app / intl，忽略大小写），未指定时用 web。</summary>
    [JsonConverter(typeof(ApiTypeJsonConverter))]
    public ApiType Api { get; set; } = ApiType.Web;
    /// <summary>下载内容字符集（如 "avmsCiAM"），非法字符忽略，未指定时用默认内容集。</summary>
    [JsonConverter(typeof(DownloadContentJsonConverter))]
    public DownloadContent Content { get; set; } = ContentSelector.DefaultFlags;
    /// <summary>混流方式（none / mpeg4 / mp4box / mkv），未指定时用 mpeg4。</summary>
    [JsonConverter(typeof(MuxModeJsonConverter))]
    public MuxMode Mux { get; set; } = MuxMode.Mpeg4;
    public string? EncodingPriority { get; set; }
    public string? DfnPriority { get; set; }
    public string? AudioQuality { get; set; }
    public bool EncodingFirst { get; set; }
    public bool OnlyShowInfo { get; set; }
    public bool ShowAll { get; set; }
    public bool HideStreams { get; set; }
    public bool SingleThread { get; set; }
    public bool NoForceHttp { get; set; }
    public string? DownloadDanmakuFormats { get; set; }
    public int CommentCount { get; set; }
    public string? CommentSort { get; set; }
    public string? CommentFormats { get; set; }
    public bool VideoAscending { get; set; }
    public bool AudioAscending { get; set; }
    public bool AllowPreview { get; set; }
    public bool SaveArchivesToFile { get; set; }
    public bool StopOnError { get; set; }
    /// <summary>交互式逐集确认（--interactive-pages）。经 AskBus 发布选项请求，由 WebSocket 事件流送达客户端应答；无订阅者时回落非交互。</summary>
    public bool InteractivePages { get; set; }
    /// <summary>交互式选择清晰度（--interactive-quality）。同上，依赖事件流（始终开启）。</summary>
    public bool InteractiveQuality { get; set; }
    /// <summary>直播录制清晰度（qn），未指定时用原画。其它选项由服务端固定 host 决定，本项随任务变化无注入风险。</summary>
    public int LiveQuality { get; set; } = BBDown.Core.Download.LiveQuality.Original;
    public string Pages { get; set; } = "";
    public string Lang { get; set; } = "";
    public bool Mtime { get; set; }
    /// <summary>下载服务器选择，写法同 --upos-host</summary>
    public string UposHost { get; set; } = BBDown.Core.Download.DownloadNodes.Default;
    public int DelayPerPage { get; set; }
    /// <summary>每个下载项的额外重试次数，未指定时为 3。</summary>
    public int MaxRetry { get; set; } = 3;
    /// <summary>区域代理的区域（cn / hk / tw / th），仅在 serve 启动参数指定的 host 非官方域名且 api 为 web / intl 时生效。</summary>
    public string Area { get; set; } = "";

    /// <summary>任务完成回调地址（仅允许公网 http/https，由服务端做 SSRF 校验）。</summary>
    public string? CallBackWebHook { get; set; }

    /// <summary>
    /// 把请求 DTO 转换为完整下载配置。服务端指定字段不在本 DTO 中，转换时显式回落为
    /// <see cref="DownloadRequest"/> 的安全默认值（空路径、官方 host、空凭据）——它们本就不在请求体里
    /// 但 record 经 STJ 反序列化时字段初始化器被跳过（改用生成构造器，字符串参数默认 null）
    /// 故在此用 <c>with</c> 填默认值，结构上杜绝远程注入
    /// </summary>
    internal DownloadRequest ToDownloadRequest( )
    {
        var r = JsonSerializer.Deserialize(
                JsonSerializer.Serialize(this, ServeRequestOptionsJsonContext.Default.ServeRequestOptions),
                ServeRequestOptionsJsonContext.Default.DownloadRequest)!;
        return r with
        {
            // 服务端指定字段不在请求约定中，回落为安全默认值（空路径 / 官方 host / 空凭据 / 不调用 aria2c）
            FFmpegPath = "",
            Mp4boxPath = "",
            Aria2cPath = "",
            Aria2cArgs = "",
            PostProcessPath = "",
            WorkDir = "",
            FilePattern = "",
            MultiFilePattern = "",
            UserAgent = "",
            UseAria2c = false,
            Host = BiliApi.MainHost,
            EpHost = BiliApi.MainHost,
            TvHost = BiliApi.TvHost,
            Cookie = "",
            AccessToken = "",
            Area = Area,
        };
    }
}
