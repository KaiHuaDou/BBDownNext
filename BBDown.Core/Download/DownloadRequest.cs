using System.Text.Json.Serialization;

namespace BBDown.Core.Download;

/// <summary>
/// 下载任务的不可变请求：由 CLI 参数解析或 serve 请求构造
/// 贯穿解析与下载全流程（<see cref="BBDown.Core.Pipeline.DownloadPipeline.RunAsync"/> → <see cref="BBDown.Core.Pipeline.WorkSetup.Build"/> / <see cref="BBDown.Core.Pipeline.VideoInfo.FetchAsync"/> / <see cref="BBDown.Core.Pipeline.PageQueue.RunAsync"/>）
/// 全部属性为 <c>init</c>：构造后不可变，任何「修正」（冲突消解、serve 覆盖路径/host）都返回新的 <see cref="DownloadRequest"/> 副本（<c>with</c>）
/// 调用方可以信赖「传入后不会被改」
/// 注意：它不是 serve 的请求约定——serve 端使用的是经过裁剪的请求 DTO
/// 服务端指定字段（路径、外部程序路径、UserAgent、Debug）不会出现在该 DTO 中，从结构上杜绝远程注入
/// </summary>
public sealed record DownloadRequest
{
    /// <summary>
    /// 输入地址或编号，写法同命令行：视频 / 番剧 / 课程 / 直播 / 专栏 / 文集 / 空间 / 稍后再看
    /// </summary>
    public string Url { get; init; } = default!;
    /// <summary>API 解析通道（web / tv / app / intl），单值选择。</summary>
    public ApiType Api { get; init; } = ApiType.Web;
    /// <summary>下载内容标志集（--get ∪ --with − --without），消费点用 <see cref="ContentSelector.Has"/> 查询。</summary>
    public DownloadContent Content { get; init; } = ContentSelector.DefaultFlags;
    /// <summary>混流方式（--mux / -m），默认 FFmpeg 混流为 MP4。</summary>
    public MuxMode Mux { get; init; } = MuxMode.Mpeg4;
    /// <summary>
    /// 视频与音频编码优先级，逗号分隔，如 `hevc,avc,flac`
    /// </summary>
    public string? EncodingPriority { get; init; }
    /// <summary>
    /// 画质优先级，逗号分隔，如 `8K 超高清, 1080P 高码率`
    /// </summary>
    public string? DfnPriority { get; init; }
    /// <summary>
    /// 音频档位优先级，逗号分隔；可填音质名或音质 id
    /// </summary>
    public string? AudioQuality { get; init; }
    /// <summary>命令行上 --encoding-priority 写在 --dfn-priority 之前时为 true；serve 模式无书写顺序，固定为 false。</summary>
    public bool EncodingFirst { get; init; }
    /// <summary>
    /// 仅解析并列出可用流，不下载
    /// </summary>
    public bool OnlyShowInfo { get; init; }
    /// <summary>
    /// 列出全部分 P 标题
    /// </summary>
    public bool ShowAll { get; init; }
    /// <summary>
    /// 调用 aria2c 下载
    /// </summary>
    public bool UseAria2c { get; init; }
    /// <summary>交互式选择清晰度（--interactive-quality）。serve 下不可用：无 stdin 可交互。</summary>
    public bool InteractiveQuality { get; init; }
    /// <summary>
    /// 不列出可用音视频流
    /// </summary>
    public bool HideStreams { get; init; }
    /// <summary>
    /// 单线程下载，用于不支持 Range 的服务器
    /// </summary>
    public bool SingleThread { get; init; }
    /// <summary>
    /// 输出调试日志
    /// </summary>
    public bool Debug { get; init; }
    /// <summary>
    /// 下载音视频时不把 HTTPS 降为 HTTP
    /// </summary>
    public bool NoForceHttp { get; init; }
    /// <summary>
    /// 弹幕格式串，逗号分隔，默认 `xml,ass`
    /// </summary>
    public string? DownloadDanmakuFormats { get; init; }
    /// <summary>要下载的评论条数，0 表示不下载评论</summary>
    public int CommentCount { get; init; }
    /// <summary>
    /// 评论排序：`hot`（热度）或 `time`（最新），空串按 `hot`
    /// </summary>
    public string? CommentSort { get; init; }
    /// <summary>
    /// 评论导出格式串，逗号分隔，默认 `json,txt`
    /// </summary>
    public string? CommentFormats { get; init; }
    /// <summary>
    /// 视频按体积升序挑选，最小优先
    /// </summary>
    public bool VideoAscending { get; init; }
    /// <summary>
    /// 音频按体积升序挑选，最小优先
    /// </summary>
    public bool AudioAscending { get; init; }
    /// <summary>
    /// 允许回退 PCDN 域名，仅在正常与 `UposHost` 均失败时使用
    /// </summary>
    public bool AllowPcdn { get; init; }
    /// <summary>
    /// 允许下载充电专属稿件的试看片段，产物文件名带 `[试看]` 前缀
    /// </summary>
    public bool AllowPreview { get; init; }
    /// <summary>直播录制清晰度（qn）。未登录时服务端会无视该值直接下发 250。</summary>
    public int LiveQuality { get; init; } = BBDown.Core.Download.LiveQuality.Original;
    /// <summary>
    /// 不替换下载服务器 host
    /// </summary>
    public bool NoForceHost { get; init; }
    /// <summary>
    /// 记录已下载分 P，再次运行时跳过
    /// </summary>
    public bool SaveArchivesToFile { get; init; }
    /// <summary>每个下载项（字幕 / 封面 / 弹幕 / 音视频 / 混流等）独立重试次数（首次尝试外的额外重试）。默认 3。</summary>
    public int MaxRetry { get; init; } = 3;
    /// <summary>
    /// 分 P 失败即停止，默认继续并在末尾汇总失败项
    /// </summary>
    public bool StopOnError { get; init; }
    /// <summary>
    /// 单 P 文件名模板；空串用默认模板
    /// </summary>
    public string FilePattern { get; init; } = "";
    /// <summary>
    /// 多 P 文件名模板；空串用默认模板
    /// </summary>
    public string MultiFilePattern { get; init; } = "";
    /// <summary>手动指定分 P 表达式（--pages）。</summary>
    public string Pages { get; init; } = "";
    /// <summary>逐集确认是否下载（--interactive-pages）。serve 下不可用：无 stdin 可交互。</summary>
    public bool InteractivePages { get; init; }
    /// <summary>
    /// 混流音频语言代码，如 `chi`、`jpn`
    /// </summary>
    public string Lang { get; init; } = "";
    /// <summary>
    /// 将混流产物的修改时间设为视频发布时间（--mtime）
    /// </summary>
    public bool Mtime { get; init; }
    /// <summary>
    /// 请求 user-agent；空串由 Core 取默认值
    /// </summary>
    public string UserAgent { get; init; } = "";
    /// <summary>
    /// 网页接口 Cookie 字符串；空串回退本地 `BBDown.data`
    /// </summary>
    public string Cookie { get; init; } = "";
    /// <summary>
    /// TV / APP 接口 access_token；空串回退本地 `BBDown.data`
    /// </summary>
    public string AccessToken { get; init; } = "";
    /// <summary>
    /// aria2c 附加参数，原样透传
    /// </summary>
    public string Aria2cArgs { get; init; } = "";
    /// <summary>外部后处理可执行文件路径；空串不启用。随请求透传而非进程级全局，GUI 并发任务互不覆盖。</summary>
    public string PostProcessPath { get; init; } = "";
    /// <summary>
    /// 下载输出目录；空串用进程当前目录
    /// </summary>
    public string WorkDir { get; init; } = "";
    /// <summary>
    /// FFmpeg 路径；空串在程序目录与 PATH 中查找
    /// </summary>
    public string FFmpegPath { get; init; } = "";
    /// <summary>
    /// MP4Box 路径；空串在程序目录与 PATH 中查找
    /// </summary>
    public string Mp4boxPath { get; init; } = "";
    /// <summary>
    /// aria2c 路径；空串在程序目录与 PATH 中查找
    /// </summary>
    public string Aria2cPath { get; init; } = "";
    /// <summary>
    /// 自定义 CDN 服务器；空串用接口下发的地址
    /// </summary>
    public string UposHost { get; init; } = "";
    /// <summary>
    /// 分 P 之间的间隔秒数，默认 `0`
    /// </summary>
    public int DelayPerPage { get; init; }
    /// <summary>
    /// API 请求 host，默认官方域名
    /// </summary>
    public string Host { get; init; } = BiliApi.MainHost;
    /// <summary>
    /// 番剧与影视 API 请求 host，默认官方域名
    /// </summary>
    public string EpHost { get; init; } = BiliApi.MainHost;
    /// <summary>
    /// TV 端 API 请求 host，默认官方域名
    /// </summary>
    public string TvHost { get; init; } = BiliApi.TvHost;
    /// <summary>
    /// BiliPlus 区域：`hk` / `tw` / `th`；其他取值视为未指定
    /// </summary>
    public string Area { get; init; } = "";
    /// <summary>
    /// 配置文件路径；空值不读取配置文件，由宿主在解析参数时填入
    /// </summary>
    public string? ConfigFile { get; init; }

    /// <summary>
    /// 返回遮蔽了 Cookie / AccessToken 的副本，用于调试日志，避免凭据明文泄露
    /// 类型为扁平值对象，<c>with</c> 即浅克隆，等价于原 JSON 深拷贝但无序列化开销
    /// </summary>
    internal DownloadRequest WithSecretsRedacted( )
    {
        return this with { Cookie = "", AccessToken = "" };
    }
}

/// <summary>
/// `DownloadRequest` 的源生成序列化上下文
/// </summary>
[JsonSerializable(typeof(DownloadRequest))]
public partial class DownloadRequestJsonContext : JsonSerializerContext;
