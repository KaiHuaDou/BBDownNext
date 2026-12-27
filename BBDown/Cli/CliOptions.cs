using System.CommandLine;
using System.Linq;

using BBDown.Core;
using BBDown.Core.Download;

namespace BBDown.Cli;

/// <summary>
/// 全部 CLI 选项与别名的静态定义，供根命令注册
/// 按 README「参数说明」的分组排列，注册顺序即 --help 显示顺序
/// </summary>
internal static class CliOptions
{
    internal static readonly Argument<string> Url = new("url") { Description = "视频地址 或 av|bv|ep|ss，也可传直播间地址进行录制" };

    // 解析模式
    // 单值枚举：非法值进 parseResult.Errors 报错退出（serve 侧为 JSON 约定，非法值按 web 处理，见 ServeRequestOptions）
    internal static readonly Option<ApiType> ApiOption = new("--api", ["-a"])
    {
        Description = "使用指定 API 解析通道：web / tv / app / intl，默认 web，忽略大小写",
        DefaultValueFactory = _ => ApiType.Web,
        CustomParser = result =>
        {
            var tokens = result.Tokens;
            var api = ApiTypeUtil.TryParse(tokens.Count == 0 ? null : tokens[^1].Value);
            if (api is null)
            {
                result.AddError("无效的 --api 值（可选 web / tv / app / intl，忽略大小写）");
                return ApiType.Web;
            }

            return api.Value;
        }
    };

    // 枚举选项的补全默认取成员名（PascalCase），与说明里的小写取值域不符；
    // 解析实际忽略大小写，故清掉默认补全后按说明中的小写取值域重新给出
    static CliOptions( )
    {
        ApiOption.CompletionSources.Clear( );
        ApiOption.CompletionSources.Add(["web", "tv", "app", "intl"]);
        MuxOption.CompletionSources.Clear( );
        MuxOption.CompletionSources.Add(["none", "mpeg4", "mp4box", "mkv"]);
        // 未匹配任何选项的「-x」样式 token 会被宽容解析吞成 url 值，落进输入解析抛「输入有误」
        // 在解析层拦截，报「未识别的参数」；URL 与简写 ID 均不以 - 开头，无误伤面
        Url.Validators.Add(result =>
        {
            foreach (var token in result.Tokens.Where(t => t.Value.StartsWith('-')))
            {
                result.AddError($"未识别的参数：{token.Value}");
            }
        });
    }
    internal static readonly Option<string> Host = new("--host", [])
    {
        Description = """
        指定区域代理 host（如 BiliPlus）。
        使用代理需要 access_token，无需 cookie；区域由 --area 指定。
        解析服务器能够获取你账号的大部分权限，请谨慎使用！
        """,
        DefaultValueFactory = _ => BiliApi.MainHost
    };
    internal static readonly Option<string> EpHost = new("--ep-host", [])
    {
        Description = """
        指定 BiliPlus EP host。
        用于代理 api.bilibili.com/pgc/view/web/season
        大部分解析服务器不支持代理该接口
        """,
        DefaultValueFactory = _ => BiliApi.MainHost
    };
    internal static readonly Option<string> TvHost = new("--tv-host", [])
    {
        Description = "自定义 TV 端接口请求 Host",
        DefaultValueFactory = _ => BiliApi.TvHost
    };
    internal static readonly Option<string> Area = new("--area", [])
    {
        Description = "（cn|hk|tw|th）区域代理的区域；仅在 --host 指向区域代理且 --api web / intl 时生效"
    };

    // 清晰度与编码
    internal static readonly Option<string> EncodingPriority = new("--encoding-priority", ["-e"])
    {
        Description = """
        视频及音频编码的选择优先级，用逗号分隔。
        例：hevc,av1,avc,flac,eac3,m4a
        """
    };
    internal static readonly Option<string> DfnPriority = new("--dfn-priority", ["-q"])
    {
        Description = """
        画质优先级，用逗号分隔。
        例：8K 超高清, 1080P 高码率, HDR 真彩, 杜比视界
        """
    };
    internal static readonly Option<string> AudioQuality = new("--audio-quality", ["-aq"])
    {
        Description = """
        音频音质优先级，用逗号分隔。
        例：杜比全景声, Hi-Res 无损, 192K
        也支持音质 id，例：30250, 30251, 30280
        """
    };
    internal static readonly Option<bool> VideoAscending = new("--video-ascending", ["-va"]) { Description = "视频升序（最小体积优先）" };
    internal static readonly Option<bool> AudioAscending = new("--audio-ascending", ["-aa"]) { Description = "音频升序（最小体积优先）" };
    internal static readonly Option<bool> InteractiveQuality = new("--interactive-quality", ["-iaq"]) { Description = "交互式选择清晰度" };
    internal static readonly Option<bool> HideStreams = new("--hide-streams", ["-hs"]) { Description = "不要显示所有可用音视频流" };
    internal static readonly Option<bool> InfoOnly = new("--info-only", ["-i"]) { Description = "仅解析而不进行下载" };
    internal static readonly Option<bool> ShowAll = new("--all", []) { Description = "展示所有分 P 标题" };

    // 下载内容
    // 内容集：string[] 默认 Arity ZeroOrMore，多个 --get/--with/--without 自动累积合并
    internal static readonly Option<string[]> Content = new("--get", ["-g"])
    {
        Description = """
        设置下载内容，内容字符：
          a：音频
          v：视频
          c：独立封面文件
          d：弹幕
          D：全部弹幕（逐段拉取，条数远多于 d）
          s：字幕
          S：AI 字幕
          o：评论
          O：全部评论（含楼中楼全部回复）
          C：封面嵌入
          m：嵌入元数据
          A：专栏 - Markdown 文件
          i：专栏 - 图片
          M：专栏 - YAML Frontmatter
        多个字符连写，如 sS；也可重复选项
        用 --with 追加、--without 移除
        """,
        DefaultValueFactory = _ => [ContentSelector.Default]
    };
    internal static readonly Option<string[]> WithContent = new("--with", ["-w"])
    {
        Description = "在 --get 基础上追加下载内容"
    };
    internal static readonly Option<string[]> WithoutContent = new("--without", ["-W"])
    {
        Description = "在 --get 与 --with 基础上移除下载内容"
    };
    internal static readonly Option<string> DownloadDanmakuFormats = new("--danmaku-formats", ["-ddf"])
    {
        Description = "指定需下载的弹幕格式，逗号分隔",
        DefaultValueFactory = _ => "xml,ass"
    };
    // 不设 ArgumentArity.ZeroOrOne：url 是位置参数，可选值会让 `bbdown --comments-count BV1xx` 把 BV 号吃成选项的值
    internal static readonly Option<int> CommentsCount = new("--comments-count", ["-cn"])
    {
        Description = "下载评论区前 N 条评论，默认 0（不下载）"
    };
    internal static readonly Option<string> CommentsSort = new("--comments-sort", ["-cs"])
    {
        Description = "评论排序：hot（热度）或 time（最新）",
        DefaultValueFactory = _ => "hot"
    };
    internal static readonly Option<string> CommentsFormats = new("--comments-formats", ["-cf"])
    {
        Description = "指定需导出的评论格式，逗号分隔",
        DefaultValueFactory = _ => "json,txt"
    };
    // 单值枚举：非法值进 parseResult.Errors 报错退出（serve 侧为 JSON 约定，非法值按 web 处理，见 ServeRequestOptions）
    internal static readonly Option<MuxMode> MuxOption = new("--mux", ["-m"])
    {
        Description = """
        none 不混流
        mpeg4 使用 FFmpeg 混流为 MP4
        mp4box 使用 MP4Box 混流
        mkv 使用 FFmpeg 混流为 Matroska
        （视频扩展名 .mp4/.mkv / 纯音频扩展名 .m4a/.mka）
        忽略大小写
        """,
        DefaultValueFactory = _ => MuxMode.Mpeg4,
        CustomParser = result =>
        {
            var tokens = result.Tokens;
            var mux = MuxModeUtil.TryParse(tokens.Count == 0 ? null : tokens[^1].Value);
            if (mux is null)
            {
                result.AddError("无效的 --mux 值（可选 none / mpeg4 / mp4box / mkv，忽略大小写）");
                return MuxMode.Mpeg4;
            }

            return mux.Value;
        }
    };
    internal static readonly Option<string> PostProcess = new("--post-process")
    {
        Description = """
        指定外部后处理进程（可执行文件路径）。
        下载完成后带特殊标记的轨道文件会交给该进程处理，成功产物替换原文件参与混流；
        进程不可用或处理失败时静默保留原文件。处理方自行获取所需信息，本程序不感知处理内容。
        """
    };
    internal static readonly Option<bool> AllowPreview = new("--allow-preview", ["-P"]) { Description = "允许下载充电专属视频的试看片段，输出文件名带 [试看] 前缀" };
    internal static readonly Option<string> Lang = new("--lang", ["-L"]) { Description = "设置混流的音频语言（代码），如 chi, jpn 等" };
    internal static readonly Option<bool> Mtime = new("--mtime", []) { Description = "将混流产物的修改时间设为视频发布时间；无发布时间或未指定时保留写入时间" };

    // 直播录制
    internal static readonly Option<int> LiveQualityOption = new("--live-quality", ["-lq"])
    {
        Description = """
        直播录制清晰度：10000 原画、400 蓝光、250 超清、150 高清、80 流畅；
        未登录时服务端通常只给到 250
        """,
        DefaultValueFactory = _ => LiveQuality.Original
    };

    // 下载方式与性能
    internal static readonly Option<bool> UseAria2c = new("--aria2c", ["-aria2"]) { Description = "调用 aria2c 进行下载（你需要自行准备可执行文件）" };
    internal static readonly Option<string> Aria2cArgs = new("--aria2c-args", [])
    {
        Description = """
        调用 aria2c 的附加参数（含空格的参数用引号包裹）。
        默认参数包含 "-x16 -s16 -j16 -k 5M"
        """
    };
    internal static readonly Option<bool> SingleThread = new("--single-thread", ["-st"])
    {
        Description = "使用单线程下载，用于不支持 Range 的服务器。"
    };
    internal static readonly Option<int> DelayPerPage = new("--delay-per-page", []) { Description = "设置下载合集分 P 之间的下载间隔时间（单位：秒）", DefaultValueFactory = _ => 0 };
    internal static readonly Option<int> MaxRetry = new("--max-retry", [])
    {
        Description = """
        每个下载项（字幕 / 封面 / 弹幕 / 音视频 / 混流等）在首次尝试之外的额外重试次数，默认 3。
        非必要项（字幕 / 封面 / 弹幕 / 背景配音 / 角色配音）重试耗尽仅跳过该项；
        音视频或混流重试耗尽则该分 P 失败。
        """,
        DefaultValueFactory = _ => 3
    };
    internal static readonly Option<string> UposHost = new("--upos-host", [])
    {
        Description = $"""
        选择下载服务器，默认 {DownloadNodes.Default}：
          [keep]      保留接口下发的地址
          [keep-pcdn] 保留带端口的 PCDN 地址，其余替换为默认备用节点
          [name]      使用内置节点：{string.Join("、", DownloadNodes.All.Select(node => node.Id))}
          其他值      作为服务器地址直接替换
        """,
        DefaultValueFactory = _ => DownloadNodes.Default,
        CustomParser = result =>
        {
            var value = result.Tokens.Count == 0 ? "" : result.Tokens[^1].Value;
            DownloadNodes.Parse(value, out var error);
            if (error is not null)
            {
                result.AddError(error);
            }

            return value;
        }
    };
    internal static readonly Option<bool> NoForceHttp = new("--no-force-http", []) { Description = "下载音视频时避免降级为 HTTP" };

    // 账号与凭据
    internal static readonly Option<string> Cookie = new("--cookie", ["-C"]) { Description = "设置字符串 cookie 用以下载网页接口的会员内容" };
    internal static readonly Option<string> AccessToken = new("--access-token", ["-token"]) { Description = "设置 access_token 用以下载 TV/APP 接口的会员内容" };
    internal static readonly Option<string> UserAgent = new("--user-agent", ["-ua"]) { Description = "指定 user-agent，否则使用随机 user-agent" };

    // 文件、路径与调试
    internal static readonly Option<string> FilePattern = new("--file-pattern", ["-F"])
    {
        Description = $"""
        使用内置变量自定义单 P 存储文件名：
        {string.Join("\n", SavePath.Variables.Select(v => $"{v.Token}：{v.Description}"))}
        """,
        DefaultValueFactory = _ => SavePath.SinglePageDefaultSavePath
    };
    internal static readonly Option<string> MultiFilePattern = new("--multi-file-pattern", ["-M"])
    {
        Description = "使用内置变量自定义多 P 存储文件名，变量同 --file-pattern",
        DefaultValueFactory = _ => SavePath.MultiPageDefaultSavePath
    };
    internal static readonly Option<string> Pages = new("--pages", ["-p"])
    {
        Description = """
        选择分 P。
          all              全部
          8                单集
          1,2,5            逗号列表
          3-5              闭区间（含两端：3,4,5）；3-3 仅第 3 集
          16-              开区间，到末集
          -22              开区间，从首集到 22
          1,6-10,15-latest 混合形式
          latest / new     最后一集（最新一集）
          last / LAST      倒数第二集
        关键字大小写不敏感；越界数字自动夹紧到有效边界；非法项忽略并提醒。
        """
    };
    internal static readonly Option<bool> InteractivePages = new("--interactive-pages", ["-iap"]) { Description = "逐集确认是否下载：[y] 要，[n] 不要，[a] 剩余全部要，[q] 剩余全部不要，回车=不要" };
    internal static readonly Option<string> WorkDir = new("--work-dir", ["-cwd"]) { Description = "设置下载输出目录" };
    internal static readonly Option<string> FFmpegPath = new("--ffmpeg-path", []) { Description = "设置 FFmpeg 的路径" };
    internal static readonly Option<string> Mp4boxPath = new("--mp4box-path", []) { Description = "设置 MP4Box 的路径" };
    internal static readonly Option<string> Aria2cPath = new("--aria2c-path", []) { Description = "设置 aria2c 的路径" };
    internal static readonly Option<bool> SaveRecords = new("--save-records", []) { Description = "将下载过的视频记录到本地文件中，用于后续跳过下载同个视频" };
    internal static readonly Option<bool> StopOnError = new("--stop-on-error", [])
    {
        Description = """
        遇到分 P 下载失败时立即停止，而不是继续下载其余分 P。
        默认继续，并在末尾汇总失败的分 P 后非零退出。
        """
    };
    internal static readonly Option<string> ConfigFile = new("--config", ["-c"])
    {
        // 不设默认值：未显式指定时 ConfigParser 回退到程序目录下的 BBDown.config（README 约定）
        // 设了默认值会让该回退成为死分支，实际按进程 cwd 查找
        Description = "读取指定的 BBDown 本地配置文件"
    };
    internal static readonly Option<bool> Utf8Output = new("--utf8-output")
    {
        Recursive = true,
        Description = "标准输出或标准错误被重定向时，使用 UTF-8（无 BOM），默认保留原编码"
    };
    internal static readonly Option<bool> Debug = new("--debug", ["-D"]) { Description = "输出调试日志" };
}
