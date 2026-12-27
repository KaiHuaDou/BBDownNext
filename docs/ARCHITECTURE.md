# BBDown 架构说明

本文档描述 BBDown 的项目结构、模块职责、核心流程与技术设计，供二次开发、排错与贡献代码参考。所有描述均基于当前源码，涉及的具体类/文件以仓库实际为准。

---

## 1. 概览

BBDown 是一个基于 **.NET 11** 的哔哩哔哩视频下载 / 解析命令行工具，定位为单文件可执行体（`dotnet publish -p:PublishAot=true` 可产出 AOT 原生二进制）。整体被拆为三块：

- **`BBDown`**：入口可执行项目（SDK `Microsoft.NET.Sdk.Web`），负责命令行解析、serve 服务器模式与入口编排；下载能力全部在 `BBDown.Core`。
- **`BBDown.Core`**：核心类库（`IsAotCompatible=true`），负责下载编排、媒体下载、混流、直播、登录、解析、字幕、弹幕等全部可复用能力。
- **`BBDown.GUI`**：图形界面（Avalonia，`net11.0-windows`），直接引用 `BBDown.Core` 下载库，以库调用方式执行下载（非子进程调用 `BBDown.exe`），AOT 单文件发布。

代码层面强制 **nullable enable**、**`TreatWarningsAsErrors=true`**、**集中式包版本管理**（`Directory.Packages.props`），并以 `System.Text.Json` **源生成器**（`JsonSerializerContext`）替代运行时反射，保证 AOT 裁剪安全。

三个项目的依赖方向如下（`BBDown.GUI` 与 `BBDown` 都只依赖 `BBDown.Core`，Core 不反向依赖入口项目）：

```mermaid
flowchart LR
    subgraph CORE["BBDown.Core（下载能力单一来源，按职责分层）"]
        direction TB
        Pipeline["Pipeline<br/>下载编排主干"]
        Media["Media · Mux<br/>分 P 下载与混流"]
        Download["Download<br/>域模型与传输"]
        Live["Live<br/>直播录制（独立链路）"]
        Auth["Auth<br/>登录与凭据"]
        Fetcher["Fetcher<br/>信息获取"]
        PlayUrl["PlayUrl<br/>播放地址解析"]
        Opus["Opus<br/>专栏导出（独立链路）"]
        Comment["Comment · Entity · Util<br/>评论与基础设施"]
    end

    CLI["BBDown 入口<br/>(Cli · Serve · Program)"] --> CORE
    GUI["BBDown.GUI<br/>(Avalonia 桌面端)"] --> CORE
```

---

## 2. 项目结构

```
BBDown/
├── BBDown/                 # 入口可执行项目 (Sdk.Web, PackAsTool)，命名空间 BBDown
│   ├── Program.cs          # Main、全局取消、RunApp 入口编排（专栏/直播分流）
│   ├── ProgressBar.cs      # 控制台进度条渲染器（接收 ProgressSampler 采样回调）
│   │
│   ├── Cli/                # 命名空间 BBDown.Cli — 命令行解析
│   │   ├── CliOptions.cs           # 全部 CLI 选项与别名的静态定义（按 README 分组，注册顺序即 --help 顺序）
│   │   ├── CommandLineInvoker.cs   # GetRootCommand 装配与参数 → DownloadRequest 映射
│   │   ├── SubCommands.cs          # login / serve 子命令装配（选项与动作，不含业务逻辑；login 下挂 status / refresh）
│   │   ├── ConfigParser.cs         # 配置文件解析 (仅补齐命令行未指定项)
│   │   └── LiveProgress.cs         # 直播录制单行进度渲染（显示宽度按 Utils.CellWidth 计）
│   │
│   └── Serve/              # 命名空间 BBDown.Serve — serve 模式
│       ├── BBDownServer.cs             # 服务装配：SetUpServer / 令牌鉴权 / CORS / 并发限流
│       ├── DownloadTask.cs             # serve 任务状态/快照 record（DownloadStatus / DownloadTask / DownloadTaskSnapshot，Cts [JsonIgnore]）
│       ├── ServeConfig.cs              # serve 启动参数聚合 record（取代 StartServer 散参，服务端固定不可覆盖）
│       ├── ServeRequestOptions.cs      # serve 请求可提交的子集 + CallBackWebHook（含 InteractivePages / InteractiveQuality / LiveQuality）
│       ├── ServeBindingResult.cs       # 请求绑定结果（含非法字段的回落规则）
│       ├── ApiTypeJsonConverter.cs     # serve 请求体 Api 字段字符串 ↔ ApiType 转换
│       ├── ServeRequestOptionsJsonContext.cs # serve 请求 DTO 源生成器上下文
│       ├── AppJsonSerializerContext.cs # serve 响应 DTO 源生成器上下文
│       ├── HealthStatus.cs             # /healthz 响应 record（Status / Running）
│       ├── SsrfGuard.cs                # SSRF 防护静态类（IsSafeWebHook / IsPrivateAddress / IsLoopbackUrl / WebHookClient）
│       ├── Http/ApiKeyAuthenticationHandler.cs # 令牌鉴权处理器（X-BBDown-Token / Sec-WebSocket-Protocol / ?token= 三路取令牌）
│       ├── Http/TasksSocket.cs         # WebSocket hub（/hubs/tasks 事件流）
│       ├── Http/ServeEndpoints.cs      # Minimal API 路由（/api/v1/tasks*、/healthz）
│       ├── Http/WebUiEndpoints.cs       # 内嵌 WebUI 静态资源端点（免鉴权放行页面自身）
│       ├── Http/TaskMessageBridge.cs   # Core 总线 → WebSocket 帧桥接
│       ├── Http/ServeFramesJsonSerializerContext.cs # 帧 DTO 源生成器上下文
│       ├── Tasks/TaskStore.cs          # 任务表维护（DownloadTask / Queued → Running → Finished，去重淘汰）
│       └── Tasks/TaskWorker.cs         # 消费循环 + 并发闸门 RunGatedAsync + 下载分发（含 LiveRoom / OpusArticle）
│
├── BBDown.Core/            # 核心类库 (library, IsAotCompatible)，命名空间 BBDown.Core
│   ├── Download/           # 下载域模型与传输层（跨层共用，避免模型层反向引用能力层）
│   │   ├── DownloadRequest.cs     # 不可变运行时配置 record（含 WithSecretsRedacted）
│   │   ├── RunConfig.cs           # 进程级配置 record（WorkSetup.Build 产出）
│   │   ├── WorkContext.cs         # 工作上下文 record
│   │   ├── DownloadSession.cs     # 分 P 生命周期恒定入参 record
│   │   ├── PageContext.cs         # 分 P 上下文 record
│   │   ├── PageOutcome.cs         # 分 P 写入结果 record（Media/Mux 共用，解除循环依赖）
│   │   ├── PipelineSink.cs        # 下载链路进度回吐回调（Meta / Saved / Sample，取代透传 serve 的 DownloadTask）
│   │   ├── ToolPaths.cs           # 外部工具路径不可变快照（ffmpeg / mp4box / aria2c）
│   │   ├── FetchResult.cs         # 信息获取结果 record
│   │   ├── ChargedPreviewException.cs # 充电专属试看中止异常
│   │   ├── DownloadTransportException.cs # 远端传输失败异常（换地址重试的判据）
│   │   ├── ContentSelector.cs     # 下载内容标记 DownloadContent + -g/-w/-W 解析与规范化（get ∪ with − without）
│   │   ├── DanmakuFormat.cs       # 弹幕格式信息
│   │   ├── CommentFormat.cs       # 评论格式信息（与弹幕各自独立，解析逻辑不共用）
│   │   ├── MuxMode.cs             # 混流方式枚举（none / mpeg4 / mp4box / mkv）
│   │   ├── LiveQuality.cs         # 直播清晰度档位枚举
│   │   ├── DownloadUtil.cs        # 唯一下载入口（downloader 库、CDN 策略）
│   │   ├── DownloadConfig.cs      # 下载配置类（DownloadUtil 拆分出）
│   │   ├── TrackIdentity.cs       # 轨文件选择标识（写入同名 .track 旁车，换档时据此重下）
│   │   ├── DownloaderAdapter.cs   # downloader 库适配层（并行控制 / 自动续传 / 完成信号映射）
│   │   ├── CdnHost.cs             # CDN host 策略
│   │   ├── BBDownAria2c.cs        # Aria2c 下载
│   │   ├── SavePath.cs            # 文件名/路径格式化（含充电试看 [试看] 前缀）
│   │   └── PostProcessClient.cs   # 外部后处理进程的文件交换协议（DASH 轨交外部处理）
│   │
│   ├── Pipeline/           # 命名空间 BBDown.Core.Pipeline — 下载编排主干（CLI 与 serve 共用）
│   │   ├── DownloadPipeline.cs     # RunAsync 三段下载主干
│   │   ├── WorkerDispatcher.cs     # 资源类型 → 执行器的唯一分发点（CLI 与 serve 共用；独立链路 / 视频管道在此分流）
│   │   ├── WorkSetup.cs            # 进程级初始化 → RunConfig (Build / ResolveConfig / ResolveToolPaths)
│   │   ├── VideoInfo.cs            # FetchAsync 解析视频信息（标题/分 P /封面/账号探测）
│   │   ├── PageQueue.cs            # 逐分 P 编排 (RunAsync；-iap 逐集交互确认走 PageSelect.ResolveInteractive)
│   │   ├── PageSelect.cs           # 分 P 选择/范围 + 逐集交互选择
│   │   ├── InputResolver.cs        # URL/编号 → ResourceId 解析（含稍后再看 /watchlater/ 与分享链接 bvid/oid）
│   │   ├── InputResolver.Dispatch.cs # 纯字符串类型探测 TryDispatch（直播/专栏/文集/空间集合，CLI 早分流复用）
│   │   ├── LiveDownload.cs         # 直播录制编排 (RunAsync)：独立链路，不走 WorkContext
│   │   ├── OpusDownload.cs         # 专栏导出入口 (RunAsync)：独立链路，不经混流（集合运行器逐条复用）
│   │   ├── ReadListDownload.cs     # 文集导出编排：拉文章列表 → 逐篇 OpusDownload，产物落 工作目录/文集名/
│   │   ├── SpaceOpusDownload.cs    # 空间图文/动态导出：动态流(WBI)过滤 MAJOR_TYPE_OPUS → 逐条 OpusDownload
│   │   └── SpaceAudioDownload.cs   # 空间音频投稿：AU 列表分页 → 逐条 AudioDownload
│   │
│   ├── Media/              # 命名空间 BBDown.Core.Media — 单分 P 下载与封装
│   │   ├── PageDownload.cs         # 单分 P 调度：按 PagePlan 分派媒体路径与附属产物路径
│   │   ├── PagePlan.cs             # 单分 P 阶段判据（由内容集与 --info-only 派生）
│   │   ├── PreparedMedia.cs        # 媒体准备结果（PreparedDash / PreparedFlv）
│   │   ├── DashDownload.cs         # DASH 轨下载（PrepareAsync 选轨与保存路径 / RunAsync 下载与混流）
│   │   ├── FlvDownload.cs          # FLV 分段下载与合并（PrepareAsync / RunAsync 同 DASH）
│   │   ├── PageAssets.cs           # 字幕与混流封面准备，副产物写出的重试包装（WriteAsync）
│   │   ├── DanmakuDownload.cs      # 弹幕产物写出：d 采样 XML / D 分段接口两种来源共用 XML 与 ASS 的写出与清理
│   │   ├── DanmakuFetcher.cs       # DmSegMobile 分段取数（360 秒一段、四路并发、空段以 -304 判空）
│   │   ├── PlayerV2.cs             # x/player/wbi/v2 唯一取数与解析点（章节点 / 充电专属标记 / 字幕清单）
│   │   ├── CommentDownload.cs      # 评论区导出（按 --comments-formats 写入 json/txt，挂 PageQueue）
│   │   └── TrackSelect.cs          # 轨道排序、信息打印、交互选轨
│   │
│   ├── Mux/                # 命名空间 BBDown.Core.Mux — 混流与收尾
│   │   ├── MuxFinish.cs            # 混流收尾、跳过已存在、按 --mtime 设置产物修改时间与清理临时文件 (DASH/FLV 共用)
│   │   ├── Muxer.cs                # FFmpeg/MP4Box 混流、FLV 合并（混流入参统一为不可变 `MuxRequest` record）
│   │   └── ChapterMeta.cs          # 章节 metadata 文本（FFMETADATA / MP4BOX）与杜比视界支持探测
│   │
│   ├── Live/               # 命名空间 BBDown.Core.Live — 直播录制（独立链路，不依赖 WorkContext）
│   │   ├── LiveInputResolver.cs    # 直播间地址解析（live: / live.bilibili.com/{房间号}，短号换算）
│   │   ├── LiveFetcher.cs          # 拉流地址获取（http_stream + flv；带加密标记的流跳过）
│   │   ├── LiveRoomInfo.cs         # 房间信息 + 清晰度档位 LiveQuality
│   │   ├── LiveRecorder.cs         # 录制状态机（断流退避重连 / CDN failover / 编码锁定）
│   │   ├── LiveSegmentWriter.cs    # 单段 FLV 写入
│   │   ├── LiveFileNaming.cs       # 分段/产物文件名（主播名-标题-时间戳）
│   │   ├── LiveMuxer.cs            # 分段 FLV → mp4 合并（avc/hevc bitstream filter 分派、+genpts）
│   │   └── LiveSignal.cs           # 按会话标识键控的直播停录注册表（Register 支持别名占位 / TryRequestStop / LiveSignalScope，同房间并发互斥）
│   │
│   ├── Auth/               # 命名空间 BBDown.Core.Auth — 登录与凭据
│   │   ├── Login.cs                # 扫码登录公共轮询编排（QrLoginPlan / RunQrLoginAsync，接入全局取消与失败重试）；CLI 把二维码图片写到进程工作目录的 qrcode.png
│   │   ├── Login.Web.cs            # WEB 登录（BuildWebCookieResilient 多源合并 Cookie + 登录后账号名校验）
│   │   ├── Login.App.cs            # TV / APP 登录（LoginWithAppKey，各自 appkey/secret）
│   │   ├── Login.Refresh.cs        # refresh_token 续期（下载前自动 + login refresh 显式，RSA-OAEP 加密请求）
│   │   ├── Login.Sign.cs           # TV/APP 登录签名（appkey sign / 时间戳 / 随机串）
│   │   ├── Login.Status.cs         # 登录态查询（StatusAsync 编排 + Format / ExitCode 纯函数）
│   │   ├── LoginStatus.cs          # 单通道登录态 record
│   │   ├── Account.cs              # 账号探测（nav 与 account/myinfo 两个接口）
│   │   ├── AccountInfo.cs          # 账号信息
│   │   └── CredentialStore.cs      # 单一 JSON 凭据读写 (源生成器 AOT 安全)
│   │
│   ├── Fetcher/            # 命名空间 BBDown.Core.Fetcher — 信息获取
│   │   ├── NormalInfoFetcher.cs    # 普通视频信息（wbi/view）
│   │   ├── BangumiInfoFetcher.cs   # 番剧信息（pgc/view）
│   │   ├── IntlBangumiInfoFetcher.cs # 国际版番剧信息
│   │   ├── CheeseInfoFetcher.cs    # 课程信息（过滤锁定分集）
│   │   ├── FavListFetcher.cs       # 收藏夹
│   │   ├── MediaListFetcher.cs     # 合集
│   │   ├── SpaceListFetcher.cs     # UP 主空间投稿列表
│   │   ├── WatchLaterFetcher.cs    # 稍后再看
│   │   ├── FetcherRegistry.cs      # 按 ResourceId 子类型 switch 分发（缺分支编译报错）
│   │   └── BangumiNotFoundException.cs # 番剧未找到异常
│   │
│   ├── PlayUrl/            # 命名空间 BBDown.Core.PlayUrl — 播放地址解析
│   │   ├── PlayUrlRequest.cs       # 顶层 internal record struct（aidOri/aid/cid/epId 与 API 模式）
│   │   ├── PlayUrlClient.cs        # URL 构造 + 发送（WEB/TV/INTL/网页回退/v1 回退）+ appkey 常量
│   │   ├── PlayUrlResponse.cs      # 响应形状导航（data/result/video_info 节点定位、大会员判定）
│   │   ├── DashTrackReader.cs      # 纯函数：DASH JSON → 视频/音频轨（免二压两次响应并集、杜比/Hi-Res 回退）
│   │   ├── FlvTrackReader.cs       # 纯函数：FLV 分段 → 轨道
│   │   ├── IntlTrackReader.cs      # 纯函数：INTL(BiliPlus) video_info → 轨道
│   │   ├── AppTrackReader.cs       # APP(gRPC) PlayViewReply → 轨道（FetchAsync 含 gRPC 调用）
│   │   └── TrackFactory.cs         # 跨端共享：baseUrl 选择 / codec 名 / Audio 构建
│   │
│   ├── Opus/               # 命名空间 BBDown.Core.Opus — 专栏导出
│   │   ├── OpusInputResolver.cs    # 专栏地址解析
│   │   ├── OpusFetcher.cs          # 网络编排与判定（partial，含 OpusFetcher.Parse.cs / OpusFetcher.Paragraph.cs）
│   │   ├── OpusHtmlToMarkdown.cs   # HTML → Markdown 转换
│   │   ├── OpusMarkdownRenderer.cs # Markdown 渲染（YAML Frontmatter 等）
│   │   ├── OpusImageUtil.cs        # 图片下载与协议归一
│   │   ├── OpusRegexes.cs          # [GeneratedRegex] 集中声明
│   │   └── OpusDocument.cs         # 域模型
│   │
│   ├── Music/               # 命名空间 BBDown.Core.Music — 音频投稿（命名空间取名 Music 与 music-service 一致，
│   │   │                     避免 Audio 与 Entity.Audio 音轨实体同名冲突）
│   │   ├── AudioFetcher.cs         # song/info（元信息）/ web/url（播放流，恒 192K）/ song/lyric（歌词文本）
│   │   └── AudioDocument.cs        # AudioInfo / AudioPlayUrl record
│   │
│   ├── Comment/            # 命名空间 BBDown.Core.Comment — 评论区
│   │   ├── CommentFetcher.cs       # WBI 分页抓取（type/oid 参数化，覆盖视频 / 专栏 / 图文动态）
│   │   ├── CommentWriter.cs        # 按格式写入（.comments.json / .comments.txt，视频与专栏链路共用）
│   │   ├── CommentRenderer.cs      # JSON / TXT 渲染
│   │   └── CommentDocument.cs      # 评论域模型（Oid + Type 定位评论区对象）
│   │
│   ├── Entity/             # VInfo / Page / Video / Audio / ParsedResult 等
│   ├── Util/               # BV 转换、FileNameUtil(200 字节截断)、HTTPUtil(含 gRPC 传输)、BiliHeaders(网页与 APP gRPC 请求头)、SignUtil(WBI)、SubUtil、GrpcUtil(帧与状态类型)、DanmakuUtil(弹幕 xml/ass)、ProgressSampler(进度采样)、PathLock(按路径串行)、ArchiveLog、Redactor、JsonUtil、Utils、ViewPointUtil
│   ├── APP/                # APP gRPC 协议 (proto 生成代码)
│   ├── Parser.cs           # 播放地址解析入口：编排 ExtractTracksAsync + 番剧分段点映射（请求构造/发送、响应导航、轨道读取已下沉到 PlayUrl/）
│   ├── PreviewOnlyException.cs # playurl 载荷试看中止异常（is_preview=1，重试层按不可重试处理）
│   ├── PlayRestrictedException.cs # play_check 明确不可播的中止异常（重试层按不可重试处理）
│   ├── ResourceId.cs       # 联合类型（Av / Ep / Season / CheeseEp / CheeseSeason / Fav / MediaList / Series / Space / WatchLater）
│   ├── ResourceIdJsonConverter.cs # ResourceId JSON 序列化
│   ├── AppEnv.cs           # 进程级环境：AppDir / CancellationToken / Cancel()
│   ├── AppConfig.cs        # 请求级配置（cookie / token / host 三兄弟 / UA）
│   ├── AppHelper.cs        # APP PlayView 请求（载荷构造与调用）
│   ├── BiliApi.cs          # 各接口 Host/Path 常量
│   ├── ApiType.cs          # API 通道枚举（web / tv / app / intl）
│   ├── Buvid.cs            # buvid3/4 获取
│   ├── Config.cs           # 清晰度档位 (Qualities/MaxQn/DolbyVisionQn) + 调试日志开关
│   ├── IdPrefix.cs         # 输入编号前缀常量 (ep:/ss:/lists:/series:/fav:/cheese:/spaceMid:/watchLater: 等)
│   ├── Logger.cs           # 日志（Output 可注入，GUI 等宿主替换输出目标）
│   └── DEPENDENCIES.md     # 依赖架构说明
│
├── BBDown.GUI/             # 图形界面（Avalonia，net11.0-windows，AOT 单文件）
│   ├── Program.cs          # 入口：Avalonia 应用装配与启动
│   ├── App.axaml.cs        # Application 入口
│   ├── MainWindow.axaml    # 主窗口布局（任务列表 / 日志区 / 选项面板）
│   ├── MainWindow.axaml.cs # 主窗口：初始化、配置加载与关窗保存（并发数在此回放给调度器）
│   ├── MainWindow.Options.cs # 选项面板与下载参数的双向绑定（ReadOptions / ApplyOptions）
│   ├── MainWindow.Availability.cs # 按下载目标联动控件可用性与内容提示（VideoLike / Commentable 门控）
│   ├── MainWindow.PlaceholderTexts.cs # 「留空即自动值」字段的占位文本（与 Core 探测值同一来源）
│   ├── MainWindow.NamingTable.cs  # 命名变量表（来自 SavePath.Variables，双击复制占位符）
│   ├── MainWindow.Download.cs # 任务执行：b23 短链展开 → 直播/独立链路/视频管道分流 + PipelineSink 装配
│   ├── MainWindow.Tasks.cs # 任务列表交互（增量同步 / 取消 / 停止录制 / 重试 / 移除 / 并发输入校验）
│   ├── MainWindow.Progress.cs # 进度区渲染（阶段化显隐）
│   ├── MainWindow.Log.cs   # 日志区（ListBox 虚拟化 + 贴底跟随滚动 + 导出）
│   ├── MainWindow.Login.cs # 三通道扫码登录入口与登录态展示（复用 Login.QueryStatusAsync）
│   ├── MainWindow.Ask.cs   # 交互请求弹窗（逐集确认 / 选清晰度 / 选轨；异常与到期回落默认选项）
│   ├── AskDialog.axaml(.cs) # 交互弹窗视图（到期自动关闭）
│   ├── LoginWindow.axaml(.cs) # 扫码登录弹窗（通道由构造参数指定；会话标识守卫 + 重新生成二维码）
│   ├── LoginResult.cs      # 登录结果模型
│   ├── QueueRunner.cs      # 任务队列与并发池（1–8，运行中可调；TaskState 经 INPC 通知绑定）
│   ├── QueueRunner.Execute.cs # 并发执行循环（取额度 / 分发 / 归还）
│   ├── QueueStore.cs       # 队列持久化（BBDown.GUI.queue.json）
│   ├── TaskParams.cs       # 单任务参数模型 + DownloadRequest 映射
│   ├── UrlDetector.cs      # 下载目标识别（直播判定委托 Core 的 LiveInputResolver）
│   ├── ContentOption.cs    # 内容选项模型（字符键 + 描述）
│   ├── PriorityOption.cs   # 优先级选择器选项模型
│   ├── PriorityPicker.axaml(.cs) # 编码 / 画质 / 音质优先级拖拽排序选择器
│   ├── AtomicFile.cs       # 原子写文件工具
│   ├── GuiPaths.cs         # 程序 / 数据 / 队列路径解析
│   ├── ConfigStore.cs      # 面板选项便携保存（BBDown.GUI.config.json）
│   ├── StatusConverters.cs # 状态 → 颜色 / 可见性转换器
│   └── Theme.axaml         # 样式集中定义
│
├── BBDown.WebUI/           # Web 前端（Vue 3 + Vite + TypeScript，pnpm workspace，复刻 GUI 业务功能，WIP）
│   ├── src/main.ts         # 应用入口（挂 App.vue，注入状态层）
│   ├── src/App.vue         # 根组件（连接设置 / 任务提交 / 选项面板 / 任务列表 / 日志区）
│   ├── src/lib/            # 纯函数与工具：content（内容字符表）/ options（选项映射）/ availability（选项可用性联动）/ format（ETA 与耗时格式化）/ urlDetector（目标识别）/ errors / storage（localStorage）/ live（直播清晰度）
│   ├── src/api/            # 网络层：client（REST 任务控制）/ ws（WebSocket 事件流状态机，任务列表经 taskList 帧推送）
│   ├── src/state/          # 状态层：store（全局状态）/ types / snapshot（任务列表快照归一）/ taskView（任务 → 视图模型，含 ResourceId 前缀识别）/ connection（WS 订阅与重连）/ actions（提交 / 取消 / 移除 / 启动）/ useTasks（组合式封装）
│   └── src/components/      # 视图组件：ConnectionBar（状态栏）/ OptionsPanel / PriorityPicker（优先级选择器）/ TaskList / LogPanel / AskDialog / ServeSettingsDialog（连接设置弹窗）
├── BBDown.Tests/           # 针对 BBDown 的 xUnit 测试
├── BBDown.Core.Tests/      # 针对 BBDown.Core 的 xUnit 测试
└── Plugins/                # 插件（BBDown.Sample 内置模板；其余为独立 git 仓库，不进主构建）
    └── BBDown.Sample/      # 外部后处理协议示例插件与模板（见第 9 节）
```

**依赖方向**：`BBDown` → `BBDown.Core`；两个测试项目分别依赖对应实现。Core 不反向依赖入口项目，保证核心逻辑可独立测试。`BBDown.GUI` 只依赖 `BBDown.Core`，不引用 CLI 项目，无测试，由 `ci.yml`（Windows / Linux）与 `macos.yml`（macOS）构建。`Plugins/BBDown.Sample` 引用 `BBDown.Core`（协议 record 与 `BBDown.Core` 一致），以独立进程被主程序按需调起，不在主构建链路上；其余插件为独立仓库。

**入口项目职责**：`BBDown` 主项目只保留命令行解析（`Cli`，子命令装配在 `Cli/SubCommands.cs`）、serve 服务器（`Serve`）与入口编排（`Program`：独立链路早分流、异常→退出码映射）。下载链路全部在 `BBDown.Core`，`Program.RunApp` 经纯字符串探测 `InputResolver.TryDispatch` 识别独立链路类型后统一交 `WorkerDispatcher` 分发（直播 `LiveDownload` / 专栏 `OpusDownload` / 文集与空间集合 `ReadListDownload` 等运行器 / 视频管道 `DownloadPipeline`）。子命名空间之间的引用一律显式 `using`；`Serve` 引用 `Pipeline` 与 `Auth`，**反向不成立**——下载链路只通过根层的 `PipelineSink` 回调回吐进度，不认识 `BBDown.Serve.DownloadTask`（由 `just check-deps` 守护）。

---

## 3. 请求生命周期

一次下载从输入到写入的主干流程：

```
用户输入
  │
  ▼
InputResolver.ResolveIdAsync      URL/av/BV/ep/ss/md/合集/系列/收藏夹/空间/稍后再看/b23.tv/文集/空间集合 → ResourceId
  │  直播 / 专栏 / 文集 / 空间集合在入口经 TryDispatch 识别（见「独立链路分支」），
  │  视频继续走本链路
  │  md{数字} 详情页 → pgc/review/user 映射出 season_id → 解析为 Season(season_id)（整季）
  │  ss{数字} 季号 → pgc/view/web/season 取 season_id → 同样解析为 Season(season_id)（整季，与 md 对称）
  │  /watchlater/ 系列地址 → WatchLater（分享链接带 bvid/oid 时只取单个视频）
  │
  ▼
FetcherRegistry.FetchAsync     按 ResourceId 子类型 switch 分发给对应 Fetcher → VInfo(分 P 列表/标题/封面…)
  │  (Ep 先番剧后回退 cheese；番剧可按 --api intl 走 IntlBangumiInfoFetcher；WatchLater 走 WatchLaterFetcher)
  ▼
Parser.ExtractTracksAsync (编排，按 API 模式委派到 PlayUrl/*) → ParsedResult(视频轨/音频轨/FLV 分段/字幕/弹幕入口)
  │  WEB: WBI 签名(UGC)；TV: access_token；APP: gRPC + identify_v1；INTL: protobuf/json
  ▼
DownloadPipeline.RunAsync (BBDown.Core.Pipeline，三段下载主干，CLI 与 serve 共用)
  │  ① WorkSetup.Build      → RunConfig (进程级初始化、工具路径探测、优先级解析)
  │  ② VideoInfo.FetchAsync → WorkContext (标题/分 P /封面/弹幕入口)
  │  ③ PageQueue.RunAsync   → 逐分 P 编排（-iap 时先 PageSelect.ResolveInteractive 逐集交互确认；
  │                            --comments-count>0 时逐分 P 委托内先跑 CommentDownload，按 aid 去重；与视频下载互不干扰）
  │     └─ CommentDownload.RunAsync (WBI 分页抓评论 → 按 --comments-formats 写入 json/txt)
  ▼
PageDownload.RunAsync   (单分 P：按 PagePlan 分派两条路径)
  │  ├─ 附属产物路径（不取播放地址）：player（仅 s / S）→ 字幕 → 弹幕 / 独立封面
  │  ├─ 媒体路径：player + playurl → 混流封面 / 字幕 → 媒体准备 → 弹幕 / 独立封面 → 下载与混流
  │  │    ├─ DashDownload.PrepareAsync / RunAsync
  │  │    ├─ FlvDownload.PrepareAsync / RunAsync
  │  │    └─ 下载完成后调用外部后处理（PostProcessClient.TryProcessAsync：调起 --post-process 指定进程，
  │  │       对所有 DASH 轨统一处理，是否加密由处理方判断；成功产物覆盖原轨参与混流，
  │  │       未配置 / 失败 / 超时一律静默保留原文件)
  │  ├─ DownloadUtil.DownloadAsync (downloader 库：并行分片 + 自动续传)
  │  ├─ SubUtil / DanmakuUtil (字幕/弹幕)
  │  └─ MuxFinish.RunAsync (FFmpeg/MP4Box 混流 + 嵌入元数据/章节/字幕) — 统一 DASH/FLV 收尾
  ▼
写入 (SavePath 经 FileNameUtil 截断) + 写入 BBDown.archives (--save-records)
```

**独立链路分支**：输入命中 `InputResolver.TryDispatch`（纯字符串探测：直播 / 专栏 opus|cv / 文集 readlist / 空间图文 spaceOpus / 空间音频 spaceAudio / 空间动态 spaceDynamic）时，`RunApp` 早于 `WorkSetup.Build` 交 `WorkerDispatcher` 分发到对应独立链路。`WorkerDispatcher` 是 CLI 与 serve 共用的唯一分发点（serve 端 `TaskWorker.RunDownloadAsync` 亦经它执行），非视频链路不构造 `WorkContext`。集合运行器（文集 / 空间图文 / 空间音频）逐条复用单条链路（`OpusDownload` / `AudioDownload`）并聚合失败。

**直播录制分支**：直播输入（`live:` / `live.bilibili.com/{数字}` / `m.live.bilibili.com`）同样经 `WorkerDispatcher` 分流到 `LiveDownload.RunAsync`，这是一条不经 `WorkContext` / 混流主干的独立链路：

```
用户输入（直播间地址）
  │
  ▼
LiveInputResolver.TryParse    live: / live.bilibili.com/{房间号} → 真实房间号（短号换算）
  │
  ▼
LiveFetcher.FetchAsync        取 http_stream + flv 流地址、房间信息与清晰度档位（带加密标记的流跳过）
  │
  ▼
LiveRecorder.RunAsync         分段写入（断流退避重连 / CDN failover / 首段成功后编码锁定）
  │  ├─ LiveSegmentWriter      单段 FLV 写入 <dest>.<NNN>.bbdown.part
  │  └─ LiveProgress           进度回吐
  ▼
LiveMuxer.MergeSegmentsAsync  Ctrl+Break 触发：分段 FLV → 单个 mp4（avc→h264_mp4toannexb / hevc→hevc_mp4toannexb，+genpts）；Ctrl+C 中断保留分段、不合并
  ▼
写入 <主播名>-<标题>-<yyyyMMdd_HHmmss>.mp4
```

**取消令牌贯穿全链路**：全局 `CancellationTokenSource`，Ctrl+C 触发优雅取消，`OperationCanceledException` 被捕获后进程以 `130` 退出，已下载的 `.download` 临时文件保留，重跑同一条命令即可续传。直播录制同样接入该令牌：`LiveSignal` 区分 `Ctrl+Break`（停录并合并，退出码 `0`）与 `Ctrl+C`（中断保留分段，退出码 `130`）。直播停录信号 `LiveSignal` 是按 `sessionId` 键控的注册表：CLI 以房间号、GUI 以任务序号、serve 以任务 id 作为标识分别挂载停止源，`Ctrl+Break` 只停对应会话、并发录制互不干扰；录制结束（`LiveSignalScope` 释放）自动摘除挂载。

---

## 4. 四种 API 解析模式

API 通道由 `--api web|tv|app|intl` **单选**（默认 `web`，忽略大小写，非法值命令行报错退出）；仅在特定输入下自动回退 `web`（番剧 / 课程在 `tv` / `intl` 不可用、cheese 的 `intl` 等，见 `VideoInfo.NormalizeOptionsAfterFetch`）。各模式差异：

| 维度       | WEB                        | TV                     | APP                                  | INTL                |
| ---------- | -------------------------- | ---------------------- | ------------------------------------ | ------------------- |
| 目标 Host  | `api.bilibili.com`         | `api.snm0516.aisee.tv` | `api.bilibili.tv` (gRPC)             | `api.biliintl.com`  |
| 鉴权       | Cookie (`SESSDATA` 等)     | `access_token`         | `authorization: identify_v1 {Token}` | `access_token`      |
| 传输       | JSON                       | JSON                   | 手写 gRPC 帧 (`GrpcUtil` 打包/解包)  | protobuf/json       |
| WBI 签名   | 仅 UGC playurl / view / v2 | 否                     | 否                                   | 否                  |
| 清晰度限制 | 有 res/fps                 | 无 res/fps             | 番剧仅 HEVC；码率为估算              | 由 stream_list 决定 |
| 典型用途   | 普通视频、大会员网页内容   | 番剧/大会员 TV 接口    | 番剧 APP 接口                        | 东南亚国际版视频    |

关键细节：

- **WBI 签名**：仅对 **UGC** 的 playurl、`wbi/view`、`wbi/v2` 使用；当未探测到账号（`Wbi` 为空）时，所有 WBI 接口退化为不签名。番剧 / 课程的 playurl **不做 WBI 签名**。
- **APP 端 gRPC**：非 `Grpc.Net` 客户端，而是手写 HTTP POST + gzip 帧（`GrpcUtil.PackMessage` / `ReadMessage`），鉴权靠 `identify_v1` 令牌头。请求头统一由 `BiliHeaders.GetGrpcHeaders` 构造；业务状态由 `GrpcReply` 交调用方判断（分段弹幕以 `-304` 表示该段无内容）。
- **playurl 请求次数**：DASH 会先按用户 `-q` 请求一次，再额外以最高清晰度（`qn=127`）请求一次以取得「免二压 / 原始画质」视频轨（两次取并集）；**FLV 始终以 `qn=127` 请求，忽略 `-q`**。
- **v1 回退与试看判定**：WEB 番剧 / 课程 v2 接口未下发任何轨道时，回退 v1 接口（`pgc/player/web/playurl`，课程 `/pugv/` 段替换）再解析一次；payload 明示 `is_preview=1`（仅试看片段）时明确报错中止。`play_check` 存在时按范围与原因分流：`PLAY_PREVIEW` 抛 `PreviewOnlyException`、`PLAY_NONE` 与明确原因抛 `PlayRestrictedException`，两者都不重试；范围取值未知时放行。不解读其它播放端拒绝原因（DRM 等，见「加密轨道」一节）。
- **TV 通道与竖屏**：UGC 请求默认不带 `is_proj=1`，普通横屏稿件取无水印的 720P 源；响应为竖屏且最高只有 480P 时带 `is_proj=1` 重取；番剧请求不带。

---

## 5. serve 模式与鉴权

`BBDown serve` 用 ASP.NET Minimal API 暴露任务增删查接口（完整接口见 [API.md](./API.md)）。主干为 `BBDownServer`，端点注册在 `Http/ServeEndpoints.cs`、WebSocket 在 `Http/TasksSocket.cs`、任务表与消费循环在 `Tasks/`（TaskStore / TaskWorker），SSRF 防护抽到独立静态类 `SsrfGuard`，启动参数聚合为 `ServeConfig` record。设计要点：

- **令牌鉴权**：`SetUpServer` → `FinalizeAuth(url)` 仅在显式传入 `--serve-token` 时启用强制鉴权；未传入则默认免令牌开放，仅向控制台打印警告（非回环地址额外提示公网 / 局域网滥用风险）。强制鉴权时 HTTP 接口须携带 `X-BBDown-Token` 请求头，WebSocket 握手 `/hubs/tasks` 接受 `Sec-WebSocket-Protocol` 首值（浏览器无法自定义握手头），非浏览器客户端另可用 `?token=` 查询参数，否则返回 `401`。
- **请求字段收窄**：`ServeRequestOptions` 是 `DownloadRequest` 的客户端可提交的子集，刻意剔除服务端指定字段（`FFmpegPath`/`Mp4boxPath`/`Aria2cPath`/`Aria2cArgs`/`WorkDir`/`FilePattern`/`MultiFilePattern`/`Host`/`EpHost`/`TvHost`/`Cookie`/`AccessToken`... 等），这些一律以服务端启动配置为准（`ServeConfig`），即便请求传入也会被忽略；交互式选项（`InteractiveQuality`/`InteractivePages`）与直播清晰度（`LiveQuality`）保留在请求字段中，Web 前端经 WebSocket 事件流远程应答选项请求。
- **SSRF 防护**（`SsrfGuard`）：任务完成后的 `CallBackWebHook` 回调用 `IsSafeWebHook` / `IsPrivateAddress` 校验，拒绝内网 / 回环地址，仅允许公网可达端点；专用 `WebHookClient` 关闭自动重定向、直连不走系统代理，并在连接前二次校验端点 IP。
- **CORS**：默认放行**回环来源**（`SetIsOriginAllowed` 经 `TaskSocketHub.IsAllowedOrigin` 按回环与监听端口判定），非回环 `Origin` 依旧无 `Access-Control-Allow-Origin` 头、被浏览器拦截，与写端点 / WebSocket 的 Origin 校验（防 DNS rebinding）保持一致；公网暴露仍需配合反向代理与 TLS。
- **容量上限**：已完成任务保留上限 200，超出按策略淘汰。
- **任务表以 `ResourceId` 为键**（`ConcurrentDictionary<ResourceId, DownloadTask>`）：解析结果直接作键，值相等性天然去重，同资源重复提交命中同一任务；`DownloadTask.Id` 即该 `ResourceId`，JSON 序列化为规范字符串（如 `season2539`，与路径参数同一编码，见 [API.md](./API.md) 的任务标识一节）。
- **并发限流**：`--max-concurrent N`（默认 `0` = 不限制）。`SetUpServer` 在 `N > 0` 时建立 `SemaphoreSlim(N, N)`；任务经 `TaskWorker.RunGatedAsync` 在调用 `DownloadPipeline.RunAsync` 前取额度、`finally` 归还。取额度在 id 去重登记**之后**，因此排队中的任务已在 `runningTasks` 里可见，`DownloadTask.Status` 为 `Queued`，拿到额度转 `Running`，收尾转 `Finished`。`max-concurrent` 仅约束**同时下载的任务数**，多余任务排队；单个任务内部的下载并行度（分片并发）由多线程下载器自行决定，不随限流被压到 `1`。`0` 表示不限制（与 CLI 完全一致）。
- **任务状态机**：`DownloadStatus` 四态——`Pending`（enqueue 提交、尚未 start）、`Queued`（已投入执行队列、等待并发额度，仅 `--max-concurrent > 0` 时存在）、`Running`（下载中）、`Finished`（收尾，成败见 `IsSuccessful`）。`POST /api/v1/tasks?mode=enqueue` 创建 `Pending` 任务，`POST /api/v1/tasks/{id}/start` 将其转 `Queued`；`/running` 与 `/healthz` 计数排除 `Pending`（尚未占执行队列）。状态流转由 `TaskStore` 维护，详见 [API.md](./API.md)。

> 注意：任务创建 / 清理为 **POST / DELETE**，查询类（`/api/v1/tasks/*`）为 GET，详见 [API.md](./API.md)。
>
> **单任务取消**：每个 `DownloadTask` 持有与进程级 `AppEnv.CancellationToken`（关停源）`Link` 的 `CancellationTokenSource Cts`；`POST /api/v1/tasks/{id}/stop` 调用 `task.Cts.Cancel()` 取消单个运行/排队中的任务，不影响其他任务。Ctrl+C 取消全局令牌会经链接源取消所有任务。`Cts` 标记 `[JsonIgnore]`，不进入任务 DTO 的序列化。

---

## 6. 断点续传

下载统一走 [Downloader](https://www.nuget.org/packages/Downloader) 库（v7.1.0，`IsAotCompatible`），多线程分片与续传均由库实现（适配层 `DownloaderAdapter`）：

- 每条流先写入 `<目标路径>.download` 临时文件，续传元数据周期性内嵌在文件末尾；下载完成截断元数据并改名收尾。
- 重跑时 downloader 先探测服务端文件大小，与元数据一致则从各块断点续下；不一致（URL 指向的内容已变，如换画质）自动删除临时文件重下。
- 并行控制：`ParallelCount` 默认 16 条连接（`ChunkCount = ParallelCount × 4`）；`--single-thread` 或 CMCC 域名改为两片顺序下载，每片都发闭区间 Range（海外源 `akamaized.net` 不接受不带 Range 的整文件请求）；FLV 片段间并行（上限 2）× 片段内连接合计不超过 16。
- 重定向：媒体客户端关闭系统自动跟随，由 `DownloadHeaderHandler` 逐跳跟随并只放行 B 站域名（`bilivideo.com` / `bilivideo.cn` / `bilibili.com` / `akamaized.net` / `hdslb.com`），Cookie 不随跳转发往其它主机；跳到站外按远端失败上抛。
- **重跑同一条命令即可从断点继续**，范围覆盖：单条流（视频轨下完、音频轨失败 → 只补音频轨）与合集 / 多 P（某分 P 失败仅补该分 P）。所有分片（含边下边混流的临时文件）都成功后才清理临时文件。
- CDN 策略：CMCC 等特殊 CDN 强制单线程；`ReplaceUrl` 默认把 https→http（mcdn 域跳过）。
- host 替换后的直链下载失败（`HttpRequestException` / 未取消的 `TaskCanceledException` / `DownloadTransportException`，含 aria2c 退出码 2/3/4/6）且 host 确经 `CdnHost` 替换时，删掉半截文件与续传元数据后改原始直链重试一次：备用 host 不提供部分内容（如大会员影片的 APP 接口流）。本地磁盘错误与用户取消不回退。
- 轨文件同名旁车 `<路径>.track` 记录选择标识（`TrackIdentity`）：标识与本次选择不一致或缺失时整组丢弃重下，换画质后不会把旧轨当成品复用。
- 成品已完整而跳过下载时，同目标名下的 `.download` / `.aria2` 残留一并回收（`DownloadUtil.DeleteResumeArtifacts`），不触碰未完成产物的续传文件。

---

## 7. 凭据与安全模型

### 7.1 单一凭据文件 `BBDown.data`

WEB / TV / APP 三类凭据合并进**同一个 JSON 对象**（字段：`cookie` / `refresh_token` / `ts` / `tv_access_token` / `tv_ts` / `app_access_token` / `app_ts`），未登录字段为 `null`。由 `CredentialStore` 用 `System.Text.Json` **源生成器**（`CredentialJsonContext`）序列化，规避 AOT 裁剪。每次保存只更新对应字段并合并保留其余字段（登录 TV/APP 不会冲掉 WEB Cookie）。类 Unix 系统下文件权限收紧为 `600`。

### 7.2 Web Cookie 续期

`Login.TryRefreshWebCookieIfStaleAsync` 在下载前 best-effort 检测 Cookie 是否过旧，用 `refresh_token` 经 **RSA-OAEP** 加密请求续期，刷新 `cookie` 与 `refresh_token` 并回写；续期失败不影响正常下载（回退到已有 Cookie）。续期进程内仅触发一次。`Login.RefreshAsync`（`login refresh`）复用同一条链路的 `RefreshWebCookieAsync`，以 `force` 跳过服务端的「是否需要刷新」信号，失败打印原因并以退出码表达成败。

### 7.3 登录态查询

`Login.QueryStatusAsync` 并行探测三通道并按 WEB / TV / APP 顺序返回 `LoginStatus`，是 GUI 登录态展示与 `login status` 的共同来源。`Login.StatusAsync`（`login status`）在其上追加渲染（`Login.Format`）与退出码（`Login.ExitCode`）；GUI 取返回值经 `Login.Describe` 渲染到三个通道各自的状态行。WEB 走 `Account.ProbeAsync`（nav），TV / APP 走 `Account.ProbeTokenAsync`（`account/myinfo`，令牌在 query，请求不带 Cookie）；探测未完成（`LoginStatus.Verified` 为 null）与服务端否认分列两种状态。

### 7.4 传输与接口安全

- **TLS 逃生舱**：`BBDOWN_INSECURE_TLS=1` 用于关闭证书校验（无常规代理配置项，HTTPUtil 不读取系统代理）。
- **SSRF**：仅 `CallBackWebHook` 回调做内网 / 回环地址校验（`SsrfGuard`，见第 5 节）。
- **serve 令牌**：见第 5 节。
- **设备标识**：`buvid3` / `buvid4` 纯远端获取，失败时不本地伪造设备标识。

---

## 8. 字幕 / 弹幕 / 评论 / 文件名

- **字幕 (`SubUtil`)**：已登录账号优先复用 `PlayerV2` 已取得的 `x/player/wbi/v2` 字幕清单（同一分 P 不重复请求该接口），未取到时按 wbi / view / APP gRPC 的顺序重取；**未登录时只能走 APP gRPC**。AI 字幕由内容集 `S` 控制，默认集已包含。
- **弹幕 (`DanmakuDownload` / `DanmakuFetcher` / `DanmakuUtil`)**：只依赖 cid，不请求播放地址，也不请求 `x/player/wbi/v2`；内容字符 `d` 走采样接口 `comment.bilibili.com/{cid}.xml`，`D` 按 360 秒一段请求 `DmSegMobile` 合并（每段最多四路并发，单段条数可过万）。该接口对空分段与越界段返回 `grpc-status: 2` + `grpc-message: -304` 与 0 字节响应体，`DanmakuFetcher` 按「该段无内容」跳过，时长未知时整批为空才停止探测。支持 XML / ASS 两种格式（`--danmaku-formats`）；`D` 的 XML 由内存回写（`SaveAsXmlAsync`，正文非法字符替换为 U+FFFD），ASS 参数全部硬编码不可配，无去重 / 过滤。
- **评论 (`CommentFetcher` / `CommentRenderer` / `CommentWriter` / `CommentDownload`)**：走 `/x/v2/reply/wbi/main`（WBI 签名 + 游标分页），type / oid 参数化：视频稿件 `1/avid`、专栏文章 `12/cvid`、图文动态直接采用 opus/detail 下发的 `basic.comment_type / comment_id_str`（相簿区）。`--comments-count` / `-cn` 默认 `0`（不下载，且需内容集含 `o` / `O` 才真正抓取），`--comments-sort` / `-cs` 选 `hot`/`time`，`--comments-formats` / `-cf` 选 `json`/`txt`（`CommentFormat` 与弹幕格式**两个互不相干的特性，解析逻辑各自独立**）。评论区按 **oid** 绑定、与 cid / 分 P 无关：视频链路挂在 `PageQueue.RunAsync` 逐分 P 委托里用局部 `HashSet` 按 aid 去重，**DASH 与 FLV 两条路径都覆盖**，多 P 同 aid 只抓一次；专栏 / 图文链路由 `OpusDownload` 在 Markdown 写入前导出，产物齐全则跳过抓取。写入统一经 `CommentWriter`（`.comments.json` / `.comments.txt` 与 Markdown / 视频产物同名）。默认只保留一级评论内联的最多 3 条楼中楼预览，内容集含 `O`（`-g O`）才额外翻页抓全。抓取失败一律降级为「拿到多少算多少」（专栏链路整体重试耗尽后只告警，不影响 Markdown 导出），只有 WBI 签名错误（`-403`）才抛异常——评论下载与视频 / 专栏下载互不干扰。
- **文件名 (`FileNameUtil`)**：按 **UTF-8 字节数截断，上限 200 字节**（约 66 个汉字），避免过长路径；变量支持自定义日期格式 `<publishDate:yyyyMMdd>` / `<videoDate:格式>`。

---

## 9. 外部后处理（--post-process）

playurl 对部分版权内容下发加密轨道（密文为 CENC cbcs 一类）。主程序**不内置任何解密能力，也不解析任何加密特征**：下载完成后把所有 DASH 轨统一交由 `--post-process` 指定的外部进程处理；是否加密、密钥、通道与加密信息均由外部进程自行获取判断，主程序不感知。

- **调起**（`BBDown.Core/Download/PostProcessClient.cs`：`TryProcessAsync` / `Configure`）：`--post-process <exe>` 由 `CommandLineInvoker` 经 `PostProcessClient.Configure` 注册；对每条 DASH 轨写请求 JSON（`PostProcessRequest`：`Aid` / `Cid` / `Kind` / `TrackPath` / `DestPath` / `Ffmpeg`），以请求文件路径为唯一参数调起外部进程，20 秒超时。请求只携带轨道定位与本地路径，**不携带任何加密特征与凭据**。
- **接入点与降级**（`BBDown.Core/Media/DashDownload.cs`：`TryPostProcessAsync`）：DASH 轨下载完成后对视频轨 / 音频轨 / 背景音 / 配音轨统一处理——进程退出码为 0 且产物非空时，产物覆盖原轨参与混流；退出码 0 且无产物视为无需处理；未配置 `--post-process` / 进程不可用 / 超时 / 失败，一律静默保留原文件，原文件照常参与混流。FLV 分支与直播录制不经此路径（直播对带加密标记的流直接跳过，见 `LiveFetcher`）。
- **示例插件**：`Plugins/BBDown.Sample`（主仓库内置）即协议的最小实现与模板，读取请求后把轨道复制到 `DestPath` 以 0 退出，演示字段访问与成功产物路径（构建与使用见其 [README](../Plugins/BBDown.Sample/README.md)）；文件交换协议见 [PROTOCOL.md](./PROTOCOL.md)。

---

## 10. 构建与 AOT

- SDK：`Microsoft.NET.Sdk.Web`（`BBDown`）、`Microsoft.NET.Sdk`（`BBDown.Core` / 测试）、`Microsoft.NET.Sdk`（`BBDown.GUI`，Avalonia，`net11.0-windows`）。
- `BBDown.Core` 标记 `IsAotCompatible=true`；序列化一律用 `JsonSerializerContext` 源生成器（`CredentialJsonContext` / `DownloadRequestJsonContext` / `PartJsonContext` / `PostProcessJsonContext` / `AppJsonSerializerContext` / `ServeRequestOptionsJsonContext`），禁止运行时反射。
- 全局 `TreatWarningsAsErrors=true`、`Nullable enable`、`LangVersion latest`、集中式包版本（`Directory.Packages.props`）。
- 发布 AOT：`dotnet publish -c Release -r <RID> /p:PublishAot=true`。注意 AOT 下 `BBDown.data` 等 JSON 必须走源生成器，否则会被裁剪，反序列化失败。
- **图形界面发布**（`BBDown.GUI`）：`PublishAot` + `PublishSingleFile`，由 `ci.yml` 在 Windows / Linux（各 x64 / arm64，Linux 仅 glibc）、`macos.yml` 在 macOS 上发布自包含单文件，并将整个发布目录打包为 zip 上传产物，可手动触发追加到最新 Release。
- **Win7 兼容构建**（CLI，`win-x64`）：`-p:Win7Compatitable=true` 接入 YY-Thunks 与 VC-LTL，产物可在 Windows 7 直接运行（需先装 KB3140245 提供 TLS 1.1/1.2）。

> 调试构建（`dotnet build -c Debug`）不受 AOT 限制，可正常用运行时反射；仅发布 AOT 时需遵守上述约束。

---

## 11. 专栏导出链路

根命令识别到专栏地址（`https://www.bilibili.com/opus/...`、`cv{id}`、`opus{id}` 等）时，会把 B 站「专栏 / 图文」抓取并转换为 Markdown；纯图文动态（`item.type == 0`）同样按正文导出。它与音视频下载链路\*\*完全独立\*\*，单独成链，避免专栏逻辑被 `WorkSetup.Build` 的 ffmpeg 探测、混流、`SavePath.Format`（硬编码 `.mp4`）等音视频专属步骤拖累。

### 11.1 分流点

分流在 `Program.RunApp` 顶部（`InputResolver.TryDispatch` 命中专栏类型）并经 `WorkerDispatcher` 派发，**早于** `DownloadPipeline.RunAsync` 内的 `WorkSetup.Build`。文集与空间图文 / 空间动态作为集合输入复用本链路：`ReadListDownload` / `SpaceOpusDownload` 拉取列表后逐条构造专栏地址调用 `OpusDownload`，产物落在 `工作目录/{文集名|UP 名}/` 下：

```
用户输入
  │
  ▼
OpusInputResolver.TryParse(input)   opus URL / cv 号 / opus id / 前缀写法 → OpusTarget(OpusId|CvId)
  │  （裸数字一律拒绝，留给视频链路 av 号简写）
  ▼
OpusDownload.RunAsync (BBDown.Core.Pipeline)  不走 WorkSetup.Build / 不构造 WorkContext / 不探测 ffmpeg
  │  ├─ CredentialStore.LoadAll   读取 WEB Cookie（专栏可能登录可见）
  │  ├─ Buvid.InitAsync           获取 buvid3/4（沿用既有 HTTP 栈）
  │  ├─ OpusFetcher.FetchAsync     先试 opus/detail（htmlNewStyle）→ 按 TryGetCvId 判定：
  │  │                             专栏 → 回退 article/view(cv)；纯图文动态（无 cv）→ 直接按 MODULE_TYPE_CONTENT 导出
  │  ├─ DownloadCommentsAsync     内容含 o / O 时先导出评论区（先于 md 存在性早退，重跑可补抓）：
  │  │                             专栏 type=12/oid=cvid、图文取 opus/detail 下发值；WBI 密钥经 Account.ProbeAccountAsync 补齐；
  │  │                             经 CommentWriter 写入 .comments.json / .comments.txt，失败只告警
  │  ├─ OpusFetcher.ParseTopAlbum  顶部相册（MODULE_TYPE_TOP → module_top.display.album.pics）置于正文最前
  │  ├─ OpusHtmlToMarkdown        把 B 站专栏结构化的段落 JSON 转成 Markdown 模型（旧版 HTML 白名单降级，产物标记 IsRawMarkdown）
  │  ├─ OpusMarkdownRenderer      渲染标题/front matter/图片/列表/代码/公式等
  │  └─ OpusImageUtil             默认下载图片到 <标题>/images/；内容集不含 i（-W i）则保留远程链接
  ▼
内容集含 A 时写入 <标题>.md（UTF-8 无 BOM，保证 YAML Frontmatter 可被解析；-W A 只导图片与评论）
```

### 11.2 与主干的关键差异

- **不经过 `WorkSetup.Build`**：专栏不需要 ffmpeg / 账号探测 / 分 P 编排，因此**没有 ffmpeg 也能跑**；也不会因缺 ffmpeg 而抛异常。
- **不构造 `WorkContext`**：复用了 `HTTPUtil` / `Buvid` / `CredentialStore` 等底层能力，但绕开了 `WorkContext` 这一音视频上下文。
- **不用 `SavePath.Format`**：输出文件名由 `FileNameUtil.GetValidFileName` 直接处理，按 `<标题>.md` 写入，图片进 `<标题>/images/`，与音视频的 `.mp4` 命名体系解耦。
- **解析拆分**：`OpusFetcher` 为 partial class，拆为网络编排与判定（`OpusFetcher.cs`）/ 文档级解析（`OpusFetcher.Parse.cs`）/ 段落与节点解析（`OpusFetcher.Paragraph.cs`）三份，便于控制单文件行数。
- **复用的 HTTP 桩点**：`OpusFetcher` 经替换 `HTTPUtil.AppHttpClient` 单测，与 `BBDown.Core.Tests` 中其他 HTTP 测试共用串行集合，避免 HttpClient 静态字段竞争。
- **评论导出复用主干组件**：`DownloadCommentsAsync` 与视频链路共用 `CommentFetcher` / `CommentWriter` / `CommentDocument`，但 WBI 密钥不走 `VideoInfo.FetchAsync` 的探测点，而是在本链路内经 `Account.ProbeAccountAsync` 补齐（专栏链路没有视频信息获取步骤，nav 探测需自行触发）。
- **AOT 约束一致**：`OpusFetcher` 解析接口 JSON 一律用 `JsonDocument` / `GetProperty`，不依赖运行时反射，与全项目 AOT 策略一致。

### 11.3 serve 模式说明

v1 的 `serve` JSON API 面向音视频、直播、专栏（opus / cv）与集合（文集 / 空间图文 / 空间音频 / 空间动态）任务：`TaskWorker.RunDownloadAsync` 经 `WorkerDispatcher` 按 `ResourceId` 分发（与 CLI 同一分发点），`LiveRoom` 走直播录制链路、`OpusArticle` 走专栏导出链路、集合类型走各集合运行器，其余走视频管道。

---

## 12. BBDown.WebUI（Web 前端）

`BBDown.WebUI` 是 serve 模式的 Web 前端（Vue 3 + Vite + TypeScript，pnpm workspace），目标复刻 GUI 业务功能，当前为 WIP（尚未生产可用）。它不内置下载能力，全部经 serve 的 REST（任务提交 / 取消 / 移除 / 清空 / 启动）与始终开启的 WebSocket 事件流（`/hubs/tasks`，任务列表与完成态由 `taskList` 帧推送驱动）与 `BBDown serve` 通信。设计要点：

- **状态层与视图分离**：`state/` 持有全局状态（`store` + `types`），`snapshot` 把 WS 推送的 `taskList` 快照归一到统一视图模型，`taskView` 把 `DownloadTask` 映射为视图模型（按 `ResourceId` 规范 id 前缀识别资源类型）；`connection` 管理 WebSocket 订阅与重连，`actions` 收口提交 / 取消 / 移除 / 启动，`useTasks` 为组合式封装。
- **网络层**：`api/client` 负责 REST 任务控制（提交 / 取消 / 移除 / 清空 / 启动），`api/ws` 维护始终开启的 WebSocket 事件流连接（任务列表与完成态由 `taskList` 帧推送，断线指数退避自动重连）。凭据由 serve 启动参数 `--cookie` / `--access-token` 指定，留空回落服务端本机 `BBDown.data`（CLI / GUI 的 `login` 命令写入）；任务请求不含凭据字段，「设置」中填写的是 serve 地址与鉴权令牌，持久化于浏览器 `localStorage`。
- **纯函数优先**：`lib/` 下 `content`（内容字符表与顺序）、`options`（选项映射）、`availability`（选项可用性联动）、`format`（ETA 与耗时格式化）、`urlDetector`（下载目标识别）、`live`（直播清晰度）均为可单测纯函数，测试在 `src/__tests__/` 与 `src/state/*.spec.ts`。
- **视图组件**：`ConnectionBar`（纯状态栏，地址 / 令牌展示与「设置」入口）、`OptionsPanel`（内容 / 下载 / 解析选项，serve 接口排除的字段禁用并标注原因）、`PriorityPicker`（优先级选择器）、`TaskList`（任务队列与状态）、`LogPanel`（日志区）、`AskDialog`（交互选项弹窗）、`ServeSettingsDialog`（连接设置弹窗，地址与令牌 localStorage 持久化）。两枚弹窗均由 App 根层持有，避免组件内部 `Teleport`。

构建与运行见 [README](./README.md)「Web 前端」节。