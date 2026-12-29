# 更新日志

本项目的所有显著变更都将记录在此文件中。

本项目遵循 [SemVer](https://semver.org/lang/zh-CN/) 约定，文件格式基于 [Keep a Changelog](https://keepachangelog.com/zh-CN/1.1.0/)。

本文件的内容基于对代码实际差异的比对（而非提交信息），以准确反映用户可见的行为变化。

## [v2.3.4]

### 新增

- **文件修改时间**
    - 新增 `--mtime` 选项，将混流产物的修改时间设为视频发布时间；未指定或无发布时间时保留写入时间
    - GUI 与 WebUI 下载选项同步提供该项，`--mux none`、仅解析与非视频域下禁用
    - serve 请求字段同步支持 `mtime`
- **下载服务器选择**
    - `--upos-host` 默认 `[coso1]`，支持 `[keep]`、`[keep-pcdn]`、`[name]` 内置节点与裸服务器地址
    - GUI 下载选项与 WebUI 同步提供该输入，serve 请求字段 `uposHost` 写法相同

### 变更

- 移除 `--no-force-host` 与 `--allow-pcdn`，以及对应的 GUI / WebUI / serve 字段
- `--area` 仅在 `--host` 指向区域代理且 `--api web / intl` 时生效，取值域增加 `cn`

### 修复

- **TV 通道横屏视频带平台水印**
    - `--api tv` 的 UGC 请求默认不带 `is_proj=1`，横屏稿件取无水印的 720P 源；响应为竖屏且最高只有 480P 时带 `is_proj=1` 重取
- 修复 `intl` 通道经 `--host` 代理取流时签名参数顺序错误导致的验签失败
- **`.NET 10` SDK 下安装全局工具报错**
    - 工具包补充 `net10.0` 资产，`dotnet tool install -g BBDownNext` 在 .NET 10 SDK 下可用

### 构建

- NuGet 推送由 nupkg 自动附带 snupkg
- `BBDownNext` 工具包附带根目录 README，`net11.0` 保持为 AOT 发布目标
- Linux glibc 产物使用 Ubuntu 20.04 LTS sysroot 链接，最低 glibc 需求为 2.31
- 修复构建 sysroot 误读宿主 dpkg 状态导致取包失败；更新 NuGet 与 WebUI 依赖

## [v2.3.3]

### 新增

- **内容字符 `D`（全部弹幕）**
    - `-g D` 按 360 秒一段请求 APP 分段接口 `DmSegMobile` 并合并，四路并发取段
    - 空白段与越界段跳过，不中断取数；同一分 P 的弹幕数远多于 `-g d`
    - 两种来源共用 `--danmaku-formats`、文件名模板与失败跳过规则
    - `d` 与 `D` 同时给出时按 `D` 处理，默认内容集不变
    - 写出 XML 时替换非法字符，单条含非法字符不中断写出
    - 命令行帮助、GUI 与 WebUI 内容勾选、文档同步加入 `D`，`--danmaku-formats` 的警告覆盖 `d / D`
- **NuGet 发布**
    - 工具包命名为 `BBDownNext`，核心库为 `BBDownNext.Core`，安装后的命令仍为 `BBDown`
    - 核心库带有 SourceLink 与符号包，公开接口收窄并补齐 XML 文档
    - 发版经 nuget.org 可信发布推送 nupkg 与 snupkg，不保存长期 API key
    - CONTRIBUTING 新增「发布」一节
- **serve 环境变量**
    - `serve` 的全部选项均可由 `BBDOWN_` 前缀环境变量提供：选项名去掉前导 `--`，连字符换为下划线并转大写
    - 示例：`BBDOWN_MAX_CONCURRENT` 对应 `--max-concurrent`
    - 命令行显式给出时优先；环境变量为空或取值非法时使用默认值
    - `serve` 命令说明同步注明
- **Docker Compose 部署**
    - `Dockerfile` 增加 WebUI 构建阶段，镜像内自动编译并嵌入 `BBDown.WebUI`，运行镜像带 FFmpeg
    - 构建镜像改用 `sdk:11.0-alpine-aot`；容器工作目录 `/downloads`，暴露 23333 端口，入口为 `BBDown serve`
    - 新增 `docker-compose.yml`：`bbdown` 服务以环境变量传入配置，挂载 `./downloads`，用 `/healthz` 做健康检查，不向宿主机发布端口
    - `caddy` 与 `nginx` 反向代理经 profile 二选一；caddy 自动申请证书，nginx 配置内嵌、证书放 `./certs`
    - 需 Docker Compose v2.23.1 及以上
- **测试补充**
    - `ContentSelector` / `PagePlan`：`D` 的解析、合并与阶段开关
    - `DanmakuFetcher` / `DanmakuUtil`：分段数、空白段判定、条目换算与 XML 写出
    - `HTTPUtil` / `GrpcUtil` / `BiliHeaders`：gRPC 请求头、trailer 优先的状态读取与帧校验
    - `DanmakuFormatInfo`：格式名忽略大小写
    - 示例插件协议测试改用 `SampleJsonContext` 并校验序列化字段名

### 修复

- **纯附属产物与播放地址解耦**
    - `-g d` / `-g D` / `-g c` / `-g s` / `-g o` 只请求各自接口
    - 取不到播放地址（大会员、付费、区域限制等）时仍写出产物，分 P 记为成功
    - `-g C` / `-g m` 单独使用时只警告，不解析播放地址，不留下临时封面

### 变更

- **GUI**
    - 主题换为 Avalonia 12.2 的 Fluent2，依赖与裁剪根改为 `Avalonia.Themes.Fluent2`
    - 优先级选择器改用 `FlexPanel` 排布
    - Windows 下启用 DWM 独立翻转降低呈现延迟
- **分 P 阶段按依赖划分**
    - 新增 `PagePlan` 推导阶段开关，DASH / FLV 拆出准备与下载两段
    - 弹幕与独立封面由 `PageAssets.WriteAsync` 统一写出，删除 `TrackSelection` 与三个内容集判定
    - 纯附属产物任务跳过播放地址解析、轨道表打印与 `--interactive-quality` 交互
    - FLV 源纯附属产物的文件名中清晰度相关变量为空，与 DASH 一致
    - 纯附属产物任务不输出充电试看提示
    - `--info-only` 的提示改为「当前仅输出信息，不受影响」
- **核心库 `net10.0` 目标**
    - `BBDownNext.Core` 同时提供 `net10.0` 与 `net11.0` 目标，net10 宿主可直接引用
    - `ResourceId` 的 `closed` 约束在 net10 下照常生效
- **格式名忽略大小写**
    - `--danmaku-formats` / `--comments-formats` 与 serve 请求字段接受任意大小写，未知值按默认格式
    - 格式名集合改为大小写不敏感，删除公开的 `DefaultFormatsNames`
- **APP gRPC 调用**
    - 未带自定义请求头时补齐 `te` 与 `grpc-accept-encoding`
    - `grpc-status` 与 `grpc-message` 优先取 trailer，缺失时再取响应头
    - 请求头构造并入 `BiliHeaders.GetGrpcHeaders`，播放信息、弹幕清单与分段弹幕共用
    - `GrpcReply` 移到 `GrpcUtil`，PlayView 的请求体构造与发送并为单一路径
- **示例插件 `Plugins/BBDown.Sample`**
    - 升级到 .NET 11，`global.json` 锁定 `11.0.101`，构建配置与测试包随主仓库更新
    - 新增源生成上下文 `SampleJsonContext` 解析请求 JSON
    - 改为把 `TrackPath` 复制到 `DestPath` 后以 0 退出，写出前清理同名旧产物
    - 退出码：参数数量不对或请求 JSON 无法解析返回 2；轨道缺失或写出失败返回 1
    - README 与 `PROTOCOL.md` 同步行为与退出码
- **CI 与发版**
    - macOS 测试与 CLI/GUI 构建拆为独立工作流 `macos.yml` / `gui-macos.yml`
    - 每个 macOS 工作流用一台运行器顺序构建 x64 与 arm64
    - `ci.yml` 的测试与 CLI 构建矩阵只留 Ubuntu 与 Windows
    - `release.yml` 缺少成功的 macOS 运行时告警并跳过 macOS 附件，其余平台照常发布
    - 打包任务只做打包与上传，移除包内容与消费方示例校验
    - 测试阶段增加示例插件协议测试
- **文档**
    - 重写 `README.md`、`docs/API.md`、`docs/PROTOCOL.md`、`docs/compared-to-upstream.md`、`SECURITY.md`、`CONTRIBUTING.md` 与 `TODO.md` 的段落结构，改为小节与表格
    - 删去评价性措辞、旧选项对照表、目录枚举与易漂移数字，文档间相对路径按所在目录书写
    - 订正运行时版本、测试框架版本、文件名模板参数、分 P 关键字与后处理超时等与代码不符的描述
    - README 新增「质量与维护」一节，安装章节增加 NuGet 说明，Docker 一节改为 Compose 部署
    - 新增 `BBDown.Core/README.md`
    - `docs/ARCHITECTURE.md` 同步分 P 阶段、弹幕来源与 gRPC 请求头，`docs/HACKS.md` 同步分 P 特判条目

### 构建

- 程序集版本升至 `2.3.3`，`global.json` 锁定 SDK `11.0.101`
- 构建期新增 `Microsoft.SourceLink.GitHub` `11.0.101`
- WebUI 的 Vite 升至 `8.4.4`，`vue-tsc` 升至 `3.4.2`，锁文件更新
- `.editorconfig` 关闭 CA1308，GUI 移除对应警告抑制
- GUI 构建并入 CLI 构建任务：Windows / Linux 进 `ci.yml`，macOS 进 `macos.yml`，删除 `gui.yml` 与 `gui-macos.yml`；PR 与推送均触发构建；发版复用产物只取 `ci.yml` 一次运行，macOS 产物取 `macos.yml`，缺失只告警
- macOS 任务固定 `macos-15`，WebUI 改由 Ubuntu 任务构建并把 dist 交给 macOS；草稿 PR 与仅改动文档、CI 工作流、Docker、示例插件的提交不跑 macOS
- osx-x64 关闭 Xcode classic 链接器，绕过 .NET 11 原生库未对齐指针在 Xcode 16 下的链接失败

## [v2.3.2]

### 修复

- **扫码登录的二维码图片找不到**
    - 图片写到 `login` 执行时所在目录的 `qrcode.png`，日志给出绝对路径；原先写在系统临时目录且提示未给位置，Windows 终端扫不了打印的二维码时无处可取
    - 图片写入失败（目录只读等）只告警，登录照常进行
- **内容选项的多值写法**
    - `--get` / `--with` / `--without` 的值允许带空格、逗号、分号，`-W "s S"`、`-W s,S` 与 `-W sS` 等价
    - 未识别的值恰好全是内容字符时，报错后补一行连写或重复选项的写法
- **配置文件里重复的数组选项丢值**
    - 同一选项写多行（如两行 `-W`）时原先只保留第一个值并报「未识别的参数」；合并时改为每个值各带一次选项名
- **serve 回调 WebHook 直连**
    - 回调 client 关闭系统代理，严格直连已校验的公网地址；原先经系统代理转发时，回调可达性受代理牵连，连接前对最终端点的私网校验拿到的是代理端点而失效
- **serve 拒绝跨 localhost 端口的浏览器请求**
    - 写端点（POST / DELETE）与 WebSocket 握手的 Origin 校验要求回环来源的端口与监听端口一致，本机其它端口上的页面按不可信来源拒绝；本机其它端口上的前端开发需用 `--cors-origin` 显式放行
- **GUI 选择弹窗长选项换行**
    - 窗口宽度 420 → 560（最小 420），高度按内容自适应；选项文本换行显示，超长标签不再被截断，选项较多时列表限高滚动
- **替换下载服务器后的回退只认 404**
    - 备用镜像与手动 CDN 返回 403、跳转到站外主机、5xx 或连接超时，改为退回播放接口给出的原始地址重试一次，而不是直接判失败；本地磁盘错误与用户取消仍按原路径上抛。aria2c 的传输类退出码（2/3/4/6）同样触发回退
- **单线程下载在海外源报 403**
    - `--single-thread` 时下载库发的是不带 Range 的整文件请求，`akamaized.net` 只接受闭区间并回 403；单线程改为两片顺序下载，每个请求都带闭区间 Range
- **下载客户端把 Cookie 送往跳转目标**
    - 媒体客户端的重定向改为逐跳判断：只跟随 B 站域名（`bilivideo.com` / `bilibili.com` / `akamaized.net` / `hdslb.com` 等），跳转到其它主机一律拒绝并把失败交给宿主替换回退，Cookie 不随跳转发往站外
- **同一 aid 的并发任务互相踩踏**
    - serve 多个任务命中同一 aid 时共用工作目录、封面与轨文件；同一 aid 的多个任务按目录串行，锁登记随最后一个使用者释放
- **每个分 P 请求两次播放器接口**
    - 章节与字幕都读 `x/player/wbi/v2`，默认内容集含字幕，等于每页两次请求；章节已取得的响应直接给字幕复用，省一次请求与一次 WBI 签名
- **换画质重跑可能混出旧轨**
    - 轨文件名不含所选画质，混流失败留下的轨会被当成成品复用；下载成功时把选择写进同名旁车（`.track`），读到不同选择或没有标识就重新下载
- **番剧 / 视频不可播放时的提示无法定位原因**
    - 解析 `play_check`：`PLAY_PREVIEW` 提示登录与大会员，`PLAY_NONE` 提示未登录 / 非会员 / 下架 / 地区限制，`limit_play_reason` 有值时按原因优先；`play_detail` 缺失时读 `play_video_type`，整片可播或取值未知不拦
    - 限制与试看按不可重试处理：原来会重试 3 次并各等一次退避
- **错误码 62012 只有原始 message**
    - 统一为「稿件仅 UP 主自己可见，需要登录 UP 主本人的账号」
- **TV 解析模式下的竖屏视频只能取到 480P**
    - `--api tv` 的 UGC 请求补 `is_proj=1`：接口对竖屏稿件不带该参数时只下发 480P（实测 1080×1920 与 2160×3840），带后恢复到 1080P；番剧请求不加，横屏稿件的最高档不变

### 变更

- **目标框架 .NET 10 → .NET 11**
    - `global.json` 锁定 SDK 11.0.100，全部项目升至 net11.0 / net11.0-windows；Docker 构建镜像升至 `sdk:11.0.100-alpine3.24`，CI musl 镜像升至 `11.0-alpine-aot`
    - 测试中内联取 `RootElement` 的 `JsonDocument.Parse` 改为 `JsonElement.Parse`，SDK 11 分析器的 CA2026 清零
- **依赖升级**
    - Avalonia 12.1.4 → 12.2.1，Downloader 5.10.2 → 7.1.0，QRCoder 1.8.1 → 1.9.0，System.CommandLine 2.0.14 → 3.0.1
    - Google.Protobuf 3.36.2 → 3.37.0，Grpc.Tools 2.85.0 → 2.86.0，Microsoft.Testing.Extensions.TrxReport 2.5.2 → 2.5.3，xunit.v3 4.0.2 → 4.0.4
    - WebUI：Vite 8.3.5 → 8.4.2、Vitest 5.0.5 → 5.1.2、UnoCSS 66.12 → 66.14、Vue 3.6.0-rc.17 → rc.19，`@vitejs/plugin-vue`、`vue-tsc`、`@types/node` 同步升级

## [v2.3.1]

### 破坏性更改

- **默认内容集纳入 AI 字幕**
    - 默认内容集 `avmsCiAM` → `avmsSCiAM`，CLI / GUI / WebUI 默认勾选同步包含 AI 字幕（`S`）；不需要时用 `-W S` 移除
    - 无 AI 字幕的视频产物不变；保存过旧内容集的 GUI 配置沿用保存值

### 修复

- **替换 host 后的直链 404 时回退原始地址**
    - 备用 host 不承载部分内容（实测大会员影片的 APP 接口流在默认备用 host 整片 404），重试沿用已替换地址，整单失败
    - 下载前对已替换直链做 Range 0-0 探测，命中 404 且 host 确经替换时改用原始地址；未替换与非 404 场景行为不变
- **跳过已完整成品时回收续传残留**
    - 成品已完整而跳过下载时（下载器跳过与混流成品跳过两处），顺带删除同目标名下的 `.download` 临时文件与 `.aria2` 控制文件，避免换用下载模式后的残留使临时目录无法回收
    - 成品存在但 `.aria2` 控制文件仍在时按未完成处理：告警后删除成品与控制文件再下载，预分配的半成品不会被当成成品跳过；只删控制文件会让下载器拒绝覆盖，整 P 以「下载未完成」失败
- **空轨道文件按未下载处理**
    - 目标文件存在但长度为 0 时删除后重新下载；原先视为已完成，混流失败后该 P 静默中止，重跑重复同一过程
- **显式工具路径不存在时告警**
    - `--ffmpeg-path` / `--mp4box-path` / `--aria2c-path` 指向不存在的文件时，明确告警并说明改用程序目录 / PATH 查找
- **CLI 未识别的参数显式报错**
    - `bbdown -n` 等未知选项现报「未识别的参数」并退出；旧流程放行进入输入解析，抛出夹杂 AOT 资源键的「输入有误 Arg_ParamName_Name, input」
    - 短选项捆绑关闭：`-ab` 按「未知选项 ab」报错，与 `-a -b` 的等价拆分移除
    - 无参数运行改为打印用法示例并退出
    - 无法识别的简写与收藏夹链接报出带原始输入的错误，AOT 下解析失败的资源键名不会拼进消息
- **Cookie 可信主机白名单放宽**
    - `www.bilibili.tv`（B 站海外站站点页）纳入白名单
    - 自定义 host（`--host` / `--ep-host` / `--tv-host`）带 scheme 或端口（如 `https://api.example.com:8443`）时同样按主机名命中，带端口 / scheme 的配置不被误判为不可信
- **番剧 / 课程 v2 空轨道回退 v1 接口**
    - WEB 通道 v2 接口未下发任何轨道时，回退 v1 接口（`pgc/player/web/playurl`，课程 `/pugv/` 段替换）再解析一次；部分内容 v2 被播放端判定拒绝下发而 v1 仍返回完整流
    - 回退触发只看「无任何轨道」，不解读播放端拒绝原因（DRM 等不属解析层职责）
- **试看片段判定**
    - playurl 载荷明示 `is_preview=1`（仅含试看片段，未登录或权限不足的典型表现）时明确报错中止，且不进入解析重试；静默把试看片段当正片下载的原有行为移除
    - 判定在 v1 接口响应（番剧 / 课程回退通道）上触发；v2 响应中该字段的节点位置未经实测
- **解析健壮性**
    - 番剧信息与收藏夹解析对 `publish` / `ugc` / `upper` 等 null 或缺失字段安全取值，单个字段异常不中断整个信息获取
    - 课程信息的 `up_info.mid` 按接口下发的数字类型读取，课程信息可正常解析
- **GUI 提示文字着色**
    - 主题画刷按当前主题变体取值，目标识别提示、内容警告、任务状态与错误日志恢复着色
    - 任务队列与日志的空态提示叠在列表之上，空列表时可见
- **GUI 目标提示行**
    - 内容警告与识别结果合为一行，有警告时整行改用提示色
    - 弹幕格式未选时提示按默认 xml + ass 下载；评论与弹幕格式复选框的勾选即时刷新该行
- **--post-process 路径含空格修复**
    - 请求文件路径改经 `ArgumentList` 传递，路径含空格时保持完整

### 变更

- **GUI 任务列表按加入顺序排列**
    - 列表位置只由加入顺序决定，任务开始与结束时行不跳动；重试的任务排到队尾
- **依赖升级**
    - Avalonia 12.1.3 → 12.1.4，xunit.v3 4.0.1 → 4.0.2

## [v2.3.0]

### 破坏性更改

- **专栏 Markdown 写入改由内容字符 `A` 控制**
    - 新增内容字符 `A`（专栏 Markdown 文件），`M` 含义不变，只控制 YAML Frontmatter 是否嵌入；默认内容集 `avmsCiM` → `avmsCiAM`，默认产物不变。
    - `-W A` / `-g i` 只下载图片与评论，不写 `.md`。
    - 写死旧串 `avmsCiM` 的脚本与 serve 请求体升级后不含 `A`，Markdown 不写入；`M` 单独选择时只警告、无产物。硬编码内容集的调用方需改用新默认串或显式补 `A`。
    - 内容字符规范顺序变为「a v c d s S o O C m A i M」，规范化输出 `avsCmiM` → `avsCmAiM`。
- **serve 请求体移除 `useAria2c` 与凭据字段**
    - 是否调用 aria2c、Cookie 与 access_token 由启动参数 `--aria2c` / `--cookie` / `--access-token` 决定，对所有任务统一生效；请求体传入这些字段会被忽略。
    - 凭据留空回落服务端本机 `BBDown.data`，经 `serve` 传凭据的调用方需改用启动参数。
    - 外部工具路径、后处理程序、user-agent、调试日志与文件命名模式同批改为启动参数指定（见「新增」），请求约定只保留任务级选项。
- **serve 的三个 host 参数改名 `--api-host` / `--api-ep-host` / `--api-tv-host`**
    - 根命令的 `--host` 是 BiliPlus host，`serve --host` 是 API 请求 Host，同名不同义；serve 侧加 `api-` 前缀消歧。写脚本时需同步改名。
- **WebUI 与 serve 的扫码登录移除**
    - 删除 `/api/v1/login/qr` 端点与 WebUI 登录弹窗；任务请求体不含 `cookie` 与 `accessToken` 字段，凭据由 serve 启动参数 `--cookie` / `--access-token` 指定，留空回落服务端本机 `BBDown.data`。CLI 的 `login` 子命令不受影响。

### 新增

- **`login status` 登录状态查询**
    - 一次输出 WEB / TV / APP 三通道状态：本地是否持有凭据、服务端是否确认登录、昵称与等级、凭据签发时间；WEB 通道服务端要求刷新时附续期提示。
    - 状态分「未登录」/「已登录」/「凭据无效」（本地有凭据但服务端不认可）/「探测失败」四种，TV / APP 凭据一并经服务端校验。
    - 退出码：至少一个通道已登录返回 `0`，其余返回 `1`。
- **`login refresh` 续期 WEB Cookie**
    - 用本地 `refresh_token` 强制向 passport 续期，成功后回写 `BBDown.data` 并打印打码后的 `SESSDATA`，失败打印原因；下载前的自动续期不受影响。
    - 退出码：成功返回 `0`，否则返回 `1`。
- **serve 启动参数补全服务端侧选项**
    - 新增 `--ffmpeg-path` / `--mp4box-path` / `--aria2c-path` / `--aria2c-args` / `--post-process` / `--user-agent` / `--file-pattern` / `--multi-file-pattern` / `--cookie` / `--access-token`，对所有任务统一生效；工具路径留空在 `PATH` 与程序目录查找，后处理程序留空即不启用，命名模板与 user-agent 留空用内置值，凭据留空回落本机 `BBDown.data`。
    - `--debug` 打开进程级调试日志，与 CLI 的 `--debug` 为同一开关。
- **WebUI 选项随下载目标类型联动**
    - 识别下载目标后禁用无关选项：直播域只留直播清晰度与网络选项，图文域只留评论与专栏项，音频域只留音频项，仅解析时禁用输出与下载类选项；被禁用的选项保留原值，提交照传、由服务端取舍。
    - 内容勾选逐项随目标域控制：视频域屏蔽专栏三项，图文域只开放专栏与评论项，音频域只开放音频。
    - 内容勾选与输出格式的无效搭配在提交区显示警告：封面嵌入 / 元数据缺音频或视频、选了弹幕格式未勾弹幕、设了评论条数未勾评论。
- **WebUI 三个优先级改用选择器**
    - 编码优先级、画质优先级、音频档位由自由文本输入改为 chips 选择器：已选项带序号、可拖拽换位、点 × 移除，未选项点击追加，一键清空。
    - 候选集与 Core 的编码、画质、音质名清单一致，输入值按候选归一。
- **测试补充**
    - `Account`：APP / TV 账号信息（`account/myinfo`）字段解析，缺失与类型异常均不抛；`GetMixinKey` 的长度守卫用例（长度 14 ~ 58 报带长度的可读错误）。
    - `Login`：状态行渲染与状态退出码。
    - `Utils`：显示宽度按东亚宽字符计 2 cell。
    - `PlayUrlResponse` / `Parser`：人机验证凭据的识别与解析入口，覆盖正常播放响应不受影响、业务错误优先两种情形。
    - `LiveSignal`：同标识重复注册抛异常且不占槽位、释放后可重录；别名占位（被占时拒绝、冲突时回滚本次新占、与主键相同不重复占位）；同一停止源对已占别名的重复占位幂等，补占遇他人占用时只回滚本次新占、先占段不受波及。

### 修复

- **账号与凭据**
    - 播放信息的人机验证凭据报成无原因的解析失败：风控窗口内 playurl 返回 `code=0` 但只有 `v_voucher` 凭据、无任何轨道，只报「未解析到任何音视频轨道」且不重试；现识别该响应并抛出可读错误，与 `code=-352` 等业务风控错误同样按 `--max-retry` 退避重试，消息指明需在浏览器完成人机验证。`--api intl` 的 `prefer_code_type` 二次请求被风控时，首轮已收集的轨道照常使用。
    - 多凭据并存时共用一份登录态与续期额度：nav 探测与 Web Cookie 续期原本是进程级单槽，serve 下首个凭据的结果会被套用到其余任务；现按凭据分键，各凭据各探测一次、各享一次续期额度。
    - 共用缓存任务的等待不可取消：`VideoInfo` / `Buvid` 的共享缓存任务解锁改用 `WaitAsync(令牌)`，单个任务取消不再连带拖死同进程内其他调用方。
    - WEB 续期确认请求的响应未读取即丢弃：补上 `using`，确认请求的响应体随处置释放。
- **地址识别**
    - GUI 目标识别的正则未锚定：地址形式改为只按 host 与路径判定，`evil.com/?x=BV1xx`、`example.com/#av123` 不被判为视频；`av123x`、`ss456a` 这类尾随字母的写法也不命中。
    - 稍后再看链接在执行侧不限域名：Core 原先对任意域的 `/watchlater` 路径一律解析为稍后再看列表，而 GUI 与 WebUI 只认 `www.bilibili.com`；现执行侧与预检一致。
    - 稍后再看页 `?page=WatchLater` 地址无法识别：与 `/watchlater` 同样按稍后再看列表处理，带 `bvid` / `oid` 参数时仍只下载单个视频。
    - GUI 与 WebUI 均可识别裸写的 `watchlater`：Core 一直接受裸写，两个界面此前不一致：GUI 拒收，WebUI 接受。
    - GUI 目标识别的域名判定改为按 Host 比对：稍后再看页与直播域名此前在原始串上做子串比对，`evil.com/?x=live.bilibili.com/1` 这类地址会被误判；现只在解析出的 `Uri` 上比对 Host 与路径。
    - WebUI 目标识别的域名判定改为按 Host 比对：稍后再看与直播间此前在原始串上做子串比对，他域携带同名片段会误判；现只在解析出的 URL 上比对 host 与路径。同时补上裸域名与协议相对的直播地址写法——此前只有 CLI 与 GUI 支持，WebUI 会拒收。
    - URL 查询参数 p 指定集数按整数匹配：`?p=03` 与 `-p 01` 同为整数匹配，选中 P3。
- **解析与下载**
    - 合集按系列回退只在服务端没给数据时进行：此前按 `InvalidOperationException` 类型分支，接口结构变更与风控也会触发整季重试并掩盖原始错误；新增带 `code` 的接口异常类型，风控（`-352`）与未登录（`-101`）直接上抛，回退期间的取消也直接上抛，不再被包成「按系列解析同样失败」。
    - 章节解析遇单个坏点即整体失败：逐字段判型并跳过坏章节，其余章节照常写入。
    - 收藏夹分页数按实际条目数收敛：条目数少于页容量时不再按页容量计算总页数，少量收藏夹的翻页次数与请求数随之下降。
    - 播放信息轨道的数值字段接受数字与数字串：`bandwidth` 与 `size` 改经 `JsonUtil.ReadLong` / `ReadDouble` 读取，接口两种形式都出现过；`ReadLong(父节点, 名)` 的既有调用点随之对字符串形式的字段解析取值，不再一律给零值。
    - WBI 密钥原串的长度守卫按置换表最大索引（58）拦截：14 ~ 58 字符的原串此前越过表尾元素（13）的守卫后仍会在取字符时越界，现与过短输入一样给出带长度的可读错误。
    - 课程链接缺 ep / ss 时报错点名两种形式：`/cheese/xxx` 早前落到「按 ep_id 解析」的兜底分支，报出指向 ep 的误导文案。
- **下载与混流**
    - aria2c 中断残留的半成品被当成品跳过：控制文件仍在时交给 aria2c `--continue` 恢复，残缺文件不流入混流。
    - 封面下载挂起时的中止判定放宽：弹幕与封面各自有独立的完成判据，封面已下完而弹幕未完成时不再误判为可中止。
    - 外部程序的标准输出可能写满管道而挂死：调用 ffmpeg / mp4box 的封装只重定向 stderr，子进程写满 stdout 管道缓冲区时父进程会永久等待；现 stdout 一并重定向读空。
    - 混流收尾对同一路径不再删两次：音频素材的清理只经 `Discard`（内含删除），重复删除与重试的阻塞等待一并去掉。
    - 产物文件名的区分标记不再顶破单段上限：专栏 / 音频的产物名先按 200 字节截断再追加动态号 / au 号，可超出 ext4 与 APFS 的单段 255 字节上限；现由标记先占字节预算。
- **直播录制**
    - 同房间并发录制按真实房间号互斥：录制先按输入串占位，原样重发同一地址的第二次录制在进网络请求前即被拒；真实房间号要等 `room_init` 换算，拿到后补占一次（输入串作为别名），短号与长号两种写法的同房间重复录制在此被拒。同一停止源的两段占位按幂等处理；其余停止源占用同一键时抛异常并回滚本次新占的槽位，先占段不受波及。GUI 的录制会话标识由任务序号改为直播间。
    - 直播录制中途非磁盘异常丢弃已写分段：达到下限的分段保留参与混流，不足下限的坏段照旧删除；保留的分段锁定编码供重试轮换。
    - FLV 签名校验容忍首读不足 3 字节：TCP 分片下首读可能只到 1 字节，且每轮读入会覆盖缓冲区头部，先到的字节必须另存；现把已到字节并入独立前缀缓冲逐轮累积，随到随判，前缀不符即刻失败。
- **serve**
    - 受理任务的重复提交放大成多次外发请求：受理先去重再解析，解析可能展开 b23 短链、抓播放页、探测 av 重定向，重复提交同一地址不该为此多次请求 B 站。
    - 重复启动的语义区分：已在运行或已结束的重复启动请求返回 409，与「任务不存在」的 404 区分；暂停态任务被停止后从暂停表移除，无法再被 start 拉起后秒取消。
    - 受理占位、入队与暂停表操作同处一把锁：`pending` 的 `Count` 检查与写入之间无原子性，超限那一刻并发的受理会一并放行；`Start` 的队列写满回填也会把 `RemoveTask` 已摘除的任务写回；running 先占位、pending 后写入之间 `RemoveTask` 会整体跳过而留下孤儿任务。现经同一把锁完成。
    - 重复提交命中暂停任务并拉起时推送任务列表变更：`NotifyChanged` 移到 `StartLocked`，经受理路径（原样 URL 去重或同资源 id 去重）拉起暂停任务时同样广播 taskList 帧。
    - 事件流的慢客户端拖住整条转发：订阅者停止读取时转发队列无界增长，单个停滞客户端会让同任务的其他订阅者饿死；现改为有界队列并按整帧丢弃最旧的进度帧，单帧发送带 15 秒超时（含排队），超时即摘除该连接。
    - 提交空 URL 不再进入下载链路：端点入口直接返回 400。
    - 任务帧不再外发保存路径：`savePaths` 只保留文件名，绝对目录布局不随任务快照与回调外发。
    - WebSocket 每连接发送锁改用弱表：普通字典在「连接已关闭、广播快照仍持有该连接」时会补加回一条永不摘除的条目，且关服路径的 `Dispose` 与在途 `WaitAsync` 竞态。
- **GUI**
    - 文字前景色在浅色主题下不达 WCAG AA：目标提示、内容告警、任务状态色与错误日志色是写死的单套色值，在浅色底上对比度 2.4 ~ 2.8:1，低于正文级文字要求的 4.5:1；现按主题变体各登记一套色值（`App.axaml` 的 `ThemeDictionaries`），两侧均过线。
    - 选项回填时的可用性重算只做一次：加载配置与「重置选项」逐项赋值会触发十余次控件事件，每次都对半应用的模型重算一遍可用性；现整段处于批改深度内，退出时统一刷新一次。五个仅签名不同的转发处理器也并为单一入口。
    - 队列的槽位唤醒不再累积许可：并发上限每调大一次就多放一个许可，等待者醒来后 CAS 连续失败形成忙等；改用换新的完成源作一次性信号，任意时刻至多一个待消费信号。
    - 关窗后调度循环可退出：取槽位时的等待不带关停令牌，窗口关闭后调度循环永远挂在那里，外层的异常处理与收尾复位都不可达；`CancelRunning` 改为 `Shutdown`，一并取消在途任务与终止调度。
    - 继续重跑时不再显示上一轮的速度与剩余时间：`Retry` 未清 `Detail` 与 ETA 基准，重跑后首个样本到达前沿用上一轮的显示。
    - 取消任务校验归属：`CancelTask` 是有状态类上的静态方法且不校验归属，任何 `TaskState` 都能取消别的任务的执行；改为实例方法并校验在运行列表内。
    - 优先级选择器展开后不越出视口：已选与未选两个列表无高度限制也各自无滚动条，多项同时选中时把所在面板顶出视口。
    - 任务列表与日志区补空态占位：与 WebUI 侧一致。
    - 持久化的原子写补落盘：写入走 `FileOptions.WriteThrough` 并显式 flush 到盘，崩溃 / 断电留下的要么是旧文件要么是新文件。
    - 队列项改为类而非记录：`ContentOption` 的勾选与可用性是随交互变的状态，记录的值等值会把它们计入，`List.Contains` / `Distinct` 随之失真。
    - 任务日志前缀只拼一次：`[任务N]` 前缀与失败行的 `[错误]` 标记原在两处分别拼装，调度回调的失败日志还漏了标记与红色；现由单一入口拼装，作用域串固定用不变文化。
    - 交互弹窗在无默认项且选项为空时抛异常，导致下载线程挂满超时。
    - 删除已无绑定的 `InfoOnlyCheckBoxChanged` 死代码。
- **WebUI**
    - 选项应答丢帧会让下载挂到超时：应答发出后弹窗保留，服务端确认结果回来才移除，失败则恢复可应答状态；重设连接前先按默认项应答挂起提问。
    - 日志面板渲染量与滚动跟随：只渲染尾部 500 行，超出部分折叠为计数；视口离开底部时不再抢滚动。
    - 剩余时间与 GUI 对齐：WebUI 原按已下载字节数除以速率外推，GUI 与 Core 按墙钟耗时外推，同一任务两个数；现两侧同源。阶段切换与进度回退（分 P 切换）一并重置耗时基准。
    - 收到无法解析的帧时报出而非静默丢弃：二进制帧、反向代理改写协议、serve 与前端版本不匹配都会走到 `JSON.parse` 失败，原先 `catch { return }` 无任何提示；现按帧类型校验字段形状，累计丢弃帧数并记入日志，连接状态不受影响。
    - 已应答记录随任务结束清理：`answeredAsks` 原只在重建连接时清空，长命标签页下随交互提问无界增长；改存任务 id 并随任务一并摘除。
    - 挂起提问随任务结束摘除：任务收尾后服务端只取消挂起的等待方（AskBus），没有 choiceResult 可等，保留弹窗会让它停在等待确认的假死状态；选项快照（`submittedOptions`）不受影响，重试按钮仍能读到提交时的选项。
    - 事件流重连后不再需要刷新页面：WebSocket 重连成功后主动重订阅，任务快照与日志接着推。
    - `*.vue` 模块声明删除：该通配声明把所有组件的 props 与 `defineEmits` 抹成 `Record<string, never>`，模板传错属性、事件名拼错都查不出来。
- **其它**
    - 批量失败的汇总消息不受列表规模放大：批量下载大量失败时，汇总消息只列前 20 项并附总数；退出输出与 serve 任务错误消息展开 `AggregateException` 时同样有界（前 100 条 + 总数）。全量拼接可达 MB 级。
    - 进度采样回调移出内部锁：回调经 `ProgressBus` 会取 CLI 渲染器的控制台写锁，与采样器内部锁构成 AB-BA 的成对条件；现改为锁内取快照、锁外回调。
    - 取消不再被当成单项失败：混流封面与字幕的下载、`Login.Refresh` 的 confirm 请求、专栏 b23 短链展开三处 `catch (Exception)` 补上取消上抛，Ctrl+C 不再继续跑后续条目。
    - Ctrl+C 处理器的控制台写入纳入同一把锁：原先裸写 `Console.WriteLine` 并改 `ResetColor` / `CursorVisible`，换行会插进进度条帧中间。
    - 其余中级项：两轨皆空时报错指向轨道而非 `Path.GetDirectoryName` 返回 null；收藏夹与合集去重未命中时回退页序号，`Page.Index` 不再跳号；`Buvid` 的三个字段与失败标志经 `Volatile` 发布；`VideoInfo` 的 Cookie 续期标志在取消时写回，进程内仍可再试；AI 字幕 `subtitle_url` 恒空的判断注明接口文档依据；配置文件切分的空格位置只扫一次、值段去掉多余空格（选项与值之间可写多空格）；`Program.cs` 删去注释掉的 `return 0;`。

### 安全

- 播放地址查询串可被上游 id 注入：playurl、字幕、view 接口的 id 与 token 取值一律转义；镜像站或自定义 `--host` 返回含 `&` `=` 的 id 即可注入任意查询参数。APP 接口的非数字 id 报出具体字段名，不抛晦涩的格式异常。
- 令牌不再经 WebSocket URL 传递：`/hubs/tasks` 握手改接受 `Sec-WebSocket-Protocol` 首值，WebUI 随之改用子协议名携带令牌；`?token=` 查询参数保留兼容。令牌因而不进服务器日志、代理记录与浏览器历史。令牌须为 HTTP token 字符集。
- 查询串只取 `?` 到 `#` 之间：此前在整个 URL 上扫描，路径段与 fragment 里的同名片段会被当成参数；返回值另做百分号解码。
- `--area` 取值域统一收在 `WorkSetup.ResolveConfig`：CLI 侧此前不校验，逐字拼进 query；serve 侧另有一套白名单。命中返回 `hk` / `tw` / `th` 的规范小写形式，其余（含 query 注入文本）回落空串。

### 变更

- **GUI 登录改为三通道分别登录**
    - 凭据区改为 WEB / TV / APP 三行，各自登录按钮与状态行；登录弹窗按所按按钮直接进入对应通道，弹窗内通道切换控件移除。
    - TV / APP 状态经服务端校验，与 `login status` 取自同一探测。
    - 文档修正：Windows 7 兼容包名为 `win7-x64`（README 原写作 `win-x64`）。
- **GUI 启动时后台续期 WEB Cookie**
    - 启动后后台做一次过期检查与续期，凭据有变化才在日志区提示；失败只记日志，不阻塞启动。
- **`--delay-per-page` 改为数值型**
    - 与 `--max-retry` 同为计数项，`abc` 这类输入在解析期即报错，不再静默回落 0。serve 请求体的 `delayPerPage` 随之由字符串改为数字。
- **文档清理**
    - 文档统一措辞，并修正 `serve` 令牌只在 WebSocket 握手接受 `?token=` 查询参数的描述。
    - 全仓注释与文档按 `AGENTS.md` 措辞规则重写：注释句尾不带标点，中文与英文 / 数字之间补半角空格，去掉变更记录式表述；规范更正：修正与实际代码相反的「配置文件覆盖命令行」注释。
    - WebSocket 握手令牌的描述直陈「使用 `Sec-WebSocket-Protocol` 头」，去掉「浏览器无法自定义请求头」等变更叙事。
    - `BBDown.WebUI/README.md` 与 `docs/ARCHITECTURE.md` 同步凭据来源（serve 启动参数或本机 `BBDown.data`）与令牌经子协议头传递；`docs/API.md` 同步 serve 启动参数与凭据说明，以及 start 端点的 409 与 404 区分。
    - 删除 `docs/PERFORMANCE.md`（工具输出，行号随代码漂移即失效）。
- **WebUI 选项区参照 GUI 重排**
    - 分区与 GUI 一致：内容 / 下载 / 解析 / 网络四节，Area 与 Upos Host 移入网络选项；API 通道由下拉改为四项单选。
    - 内容选择改列优先、每列四项，与 GUI 的纵向排布同向；「使用 aria2c」开关移除，由 serve 启动参数 `--aria2c` 决定。
    - 文字前景色三档各提亮一档，前景 / 背景对比度增大。
    - 日志头部「导出 / 清空」按钮贴右侧；移除「事件流重连中」标记，重连期间显示「事件流连接中」；serve 连接设置的说明文字精简。
- **下载器连接参数针对速度稳定调整**
    - 读取块大小 1KB → 64KB：1KB 的读取块下每秒数十万次内存分配与写盘调用挤压网络吞吐。
    - 分片并发上限 32 → 16 条连接：B 站 CDN 按客户端限制连接数，连接过多反被限速。
    - 分片数改为连接数的 4 倍（64 片轮换 16 连接），分片大小下限 8MB，小文件自动降分片数。
    - 单分片失败重试 5 → 8 次。
- **内部结构整理**（无用户可见行为变化）
    - `JsonUtil` 收拢 JSON 标量读取，fetcher 与 pipeline 中的六处私有副本删除。
    - 十六进制摘要改用 `Convert.ToHexStringLower`：WBI 与 appkey 签名、Cookie 续期的对应路径、专栏图片文件名的哈希输出逐字节不变（`SignUtilTests` 的 12 组签名向量与 `TrackFactoryTests` 的轨道向量锁定），去掉逐字节 `ToString("x2")` 与「大写转小写」两次多余分配。
    - 删除零调用者的 `Utils.GetFiles`。
    - `Login.ToQueryString` 的注释改为记录真实理由：保留手写实现的理由是编码规则与 `HttpUtility.UrlEncode` 不同（空格编成 `+`、十六进制小写、`*` 与 `~` 的处理与 `encodeURIComponent` 相反），而非 AOT 裁剪顾虑——Core 开启 `IsAotCompatible`，该类型在 trim 与 AOT 分析器下 0 告警，`BiliHeaders` 亦在调用 `HttpUtility.ParseQueryString`。

### 构建

- 程序集版本与本节对齐：`Directory.Build.props` 的 `Version` 2.2.2 → 2.3.0，启动横幅与文件属性中的版本号随之更新。
- NuGet 依赖升级：`Microsoft.Testing.Extensions.CodeCoverage` 18.11.2 → 18.12.0、`Microsoft.Testing.Extensions.TrxReport` 2.4.1 → 2.5.1。
- WebUI 依赖升级：`@types/node` 26.6.3 → 26.6.5、`@vitejs/plugin-vue` 6.0.9 → 6.0.10、`jsdom` 30.1.1 → 30.1.2、`vite` 8.3.1 → 8.3.4、`vitest` 5.0.2 → 5.0.3、`vue-tsc` 3.3.11 → 3.3.13，`pnpm-lock.yaml` 重算。

### 已知问题

- **空间动态（`spaceDynamic{mid}`）当前不可用**：获取动态列表所依赖的接口尚未找到稳定可用的形态，抓取阶段被风控层以 `412 (Precondition Failed)` 拒绝，提示「请先登录（携带有效 SESSDATA）或稍后重试」；同一环境下空间投稿、合集与普通视频解析/下载不受影响。功能入口保留，待接口确定后修复（[#2](https://github.com/KaiHuaDou/BBDownNext/issues/2)）。

## [v2.2.2]

### 新增

- **专栏 / 图文评论导出**
    - 专栏与图文动态（含文集、空间图文投稿、空间动态图文项）支持导出评论区：内容包含 `o`（前 `--comments-count` 条）或 `O`（含楼中楼全部回复）即可，与视频共用 `--comments-sort` / `--comments-formats` 选项；产物为 Markdown 同名的 `.comments.json` / `.comments.txt`。
    - 专栏文章评论取 `type=12 / oid=cvid`，图文动态直接采用 opus/detail 下发的 `comment_type / comment_id_str`（相簿区），均经实测验证。
    - 评论文件的幂等跳过：重跑专栏任务时，评论产物齐备则不再发起抓取；评论抓取失败只告警，不影响 Markdown 导出。
    - GUI：专栏 / 图文目标下开放评论与全部评论内容项、评论条数输入框与排序 / 格式选项；评论相关的「未勾选评论」警告同步覆盖专栏目标。
- **测试补充**
    - `Redactor`：`access_key` 在 URL query、JSON 体中的打码，与 `access_token` / `refresh_token` 的独立打码，非凭据参数不受影响。
    - `CredentialStore`：三类凭据并发保存后字段全部在位（读改写互斥的回归锚定）。
    - `HTTPUtil`：`IsTlsAcceptable` 默认仅接受无错误证书、`BBDOWN_INSECURE_TLS=1` 时全放行。
    - `RetryUtil`：大重试预算下退避封顶 16 秒（2 / 4 / 8 秒节奏不变）。
    - `LiveSignal`：同标识覆盖注册后，旧 scope 释放不动新注册（原子比较移除的对外契约）。
    - `LiveProgress`：状态行显示宽度对 ASCII 计 1 格、CJK 等东亚宽字符计 2 格。
    - `ProgressBar`：帧文本增量 diff（尾部追加 / 改写、缩短补空格回退）。
    - `ProgressBus`：并行测试订阅按 `Scope` 过滤，消除跨测试广播污染。
    - `CommentWriter`：评论链路 `type` / `oid` 传递、`.comments.json` / `.comments.txt` 写盘与渲染前缀。
    - `ContentSelector`：`HasChainWork` / `IsAssetOnly` 双链路中止判定、opus 模式生效集含 `o` / `O`。
    - `SavePath`：命名变量表与 `Format` 求值同步（表中每个占位符都会被替换）、占位符唯一、描述非空。
    - `SignUtil`：`AppSign` 拼接 MD5 的边界向量扩充（并入原 `Login.GetSign` 用例）。
- **GUI 选项面板重排与联动**
    - 控件可用性按下载目标统一联动：视频 / 番剧 / 专栏 / 音频 / 直播 / 空间动态各自只保留生效选项，仅解析时禁用下载相关项；内容组合不会生效时给出提示（封面嵌入 / 元数据缺音频或视频、选了弹幕格式未勾弹幕、设了评论条数未勾评论）。
    - 编码 / 画质 / 音频档位三项优先级由文本输入改为拖拽排序选择器：候选来自 `Config` 的编码名与画质 / 音质名清单，已选项从左到右即优先序，可拖拽换位、点击移除，留空保持服务端返回顺序。
    - 新增命名变量表：变量与含义来自 `SavePath.Variables`（与 CLI `--file-pattern` 帮助同源），双击行复制占位符。
    - 评论条数 / 分 P 间隔 / 每项重试改用数字输入框；API 通道改为 web / tv / app / intl 单选；「留空即有自动值」的字段以占位文本预展示自动值（FFmpeg / MP4Box / aria2c 路径探测、默认命名模式、接口主机等）。
    - 登录窗口记忆上次使用的通道；日志面板新增清空按钮；外部工具路径归入「环境选项」分组、User-Agent 与接口 Host 归入「网络选项」分组。
    - 网络选项新增 Cookie 与 Access Token 输入框：手动传入凭据，留空维持原有行为（WEB 用 BBDown.data 登录态、TV / APP 用已保存 access_token）。

### 修复

- **输入与输出**
    - 交互式选择（逐集确认 / 选轨）期间按 Ctrl+C 不再挂起：同步读入不响应取消令牌，取消被降级为一次空应答；现读入与取消句柄竞速，取消时按取消语义中断（交互线程随进程退出回收）。
    - b23.tv 短链展开改用 GET 并在读到响应头后即返回：个别短链目标对 HEAD 请求回 405 导致展开整体失败，现读到 `Location` 即释放响应，正文不下载。
    - 多分 P 下载失败的退出输出逐条展开内层异常：此前 `AggregateException` 的 Message 恒为「One or more errors occurred」，非 `--debug` 下只显示一行无信息文案。
- **下载与混流**
    - aria2c 退出码为 0 但产物未落地的错误信息可定位：按「控制文件残留（下载未完成）」与「目标文件未产出」区分，替代笼统的「下载可能存在错误」。
    - FLV 单段下载不再产出「FLV 内容配 mpegts 前置中间态」之外的坏中间轨：分段合并统一走转封装 + 拼接，移除单段直接改名的分支。
    - FLV 分段合并中途失败时保留源分段：此前每段转封装成功即删源，后续分段失败后重试拿到的是残缺列表，无法从头重转；现源分段仅在拼接成功且产物非空后删除，并新增合并产物完整性校验。
    - FLV 链路补上独立封面下载：内容含 `c` 时与 DASH 链路一致产出封面文件，独立重试、耗尽仅跳过；此前 FLV 源不产出封面，`-g c` 零产物静默成功。
    - 混流产物先写 `.muxing` 临时名、校验通过后落正名：此前直写最终路径，进程被杀留下非空半成品，重跑被「非空即跳过」误判为已完成。
- **直播录制**
    - 停录（Ctrl+Break）在会话收尾窗口期不再误判：停止信号的摘除改为原子比较移除，消除「摘除与回填之间查不到条目 → 误退化全局取消」的竞态。
    - 状态行含中文等东亚宽字符时不再残留上一帧尾迹：擦行与补齐按终端显示格数计算（宽字符占 2 格），替代按字符数计算。
    - 状态行与配置解析的间隔计时改用单调时钟：系统回拨不再导致日志漏打或狂打。
- **serve**
    - 扫码登录在会话 TTL 到期瞬间完成扫码时不再要求重来：终态会话（凭据已落盘、后台任务已结束）不受 TTL 淘汰，仍由统一清理兜底，无堆积风险。
- **GUI**
    - 队列并发数此前未回放给调度器：配置文件中的并发数只写入输入框，实际始终按默认值运行；输入框同时增加即时校验（非法值标红，保存前夹取到 1 - 8）。
    - 任务经 b23.tv 短链进入时先展开再判形态：指向直播间的短链此前会误入视频管道，现与 CLI 一致由展开后的地址路由。
    - 登录窗口二维码过期或登录失败后可点「重新生成二维码」重试，无需关窗重开；通道切换 / 重试后旧会话迟到的状态回投按会话代际丢弃，不再覆盖新会话文本。
    - 登录态探测在 WEB cookie 存在但失效（或探测失败）时继续回落探测 TV / APP 凭据，不再误报「未登录」。
    - 优先级拖拽排序器向下拖动时落点回退一位（先移除再插入的索引偏移）；空白区域落下此前永不生效，现可拖至空白移到末尾。
    - 选项弹窗在请求到期时自动关闭，弹窗过程异常回落默认选项，不再触发全局错误对话框。
    - 任务列表刷新改为引用级增量同步，其他任务的状态刷新不再重置当前选中行与滚动位置；日志面板仅在视图贴近底部时跟随滚动，上翻阅读时不再被新日志拽回。

### 安全

- debug 日志脱敏补上 `access_key`：TV / APP 通道以 `access_key` 查询参数携带令牌，与 `access_token` 是两个键，此前开 `--debug` 时令牌随 URL 原样落日志。
- playurl 全量响应不再原样写入 debug 日志：改经 8192 字符截断，与网页抓取通道的日志约定对齐（全量数据仍有 `debug_*.json` 落盘兜底）。
- 凭据文件的「读取 → 合并 → 写回」序列加互斥：serve 并发任务各自触发凭据保存时，后写者不再覆盖先写者的字段更新（丢凭据）。

### 变更

- **评论导出**
    - 评论导出 JSON 的字段 `Aid` 更名为 `Oid` 并新增 `Type`（评论区类型代码）：`Oid` 的语义为评论接口的对象 id（视频 avid / 专栏 cvid / 图文动态相簿 id），此前字段名是视频语义残留；依赖该 JSON 键的下游脚本需同步调整。
    - 图文动态的 `OpusId` 修正为取 opus/detail 的 `item.id_str`（动态 id）：此前误取 `comment_id_str`（相簿 id），导致图文产物文件名的 id 标识与 `/opus/{id}` 地址不一致。
- **下载与解析**
    - 长耗时下载项的重试退避封顶 16 秒（与直播录制重连的退避对齐），小次重试的 2 / 4 / 8 秒节奏不变。
    - 收藏夹解析翻页增加 1000 页硬上限（触界告警并返回已取条目），按服务端返回的 media_count 预估列表容量。
    - 番剧季号（ss / md 链接）解析对接口返回缺字段给出可读错误，替代晦涩的 `KeyNotFoundException`。
- **控制台输出**
    - 日志正文、进度条帧、直播状态行帧统一持进程级写锁：采样线程与日志线程并发时进度条不再插进日志正文中间；无时间戳前缀与时间戳前缀对齐同宽。
- **serve**
    - 启动动作改为真异步等待（`server.Run` 的阻塞语义挪至线程池等待）。
- **下载内容与文件命名**
    - 内容字符规范顺序重排为「a v c d s S o O C m i M」（音视频 / 弹幕字幕 / 评论 / 嵌入与专栏四组，CLI 帮助、GUI 面板与 WebUI 勾选表同序）；serve 接口与 WebUI 提交的内容集规范化字符串顺序随之变化（默认内容集的规范化输出由 `avCimMs` 变为 `avsCmiM`），字符含义与默认值 `avmsCiM` 不变。
    - `--file-pattern` 的帮助文本改由 `SavePath.Variables` 生成（与 GUI 命名变量表同源），`--multi-file-pattern` 不再重复罗列变量。
- **内部结构整理**（无用户可见行为变化）
    - 超长方法拆分：`FlvDownload.RunAsync` / `DashDownload.DownloadTracksAsync` / `InputResolver.ResolveUrlAsync` / `FavListFetcher.FetchAsync` / `PageQueue.RunAsync` 的分 P 委托；`Parser` 嵌套局部函数、`TrackSelect` 大小估算与轨道行拼接提取。
    - 重复实现收口：弹幕产出 DASH / FLV 共用、`BBDOWN_INSECURE_TLS` 判定统一为单一函数、`ProgressBus` 重复方法合并、serve WebSocket 回环来源判定复用 `SsrfGuard`、appkey 与签名密钥集中到 `BiliApi`（删除等价的 `Login.GetSign`，统一走 `SignUtil.AppSign`）。
    - `ResourceId` 判别联合改用 C# 15 `closed` 修饰符：全部子类型限定在本程序集内，消费点 switch 漏分支由编译器验证（net10.0 BCL 未内置标记类型，暂以内部 attribute 绑定）。
    - 其它：字幕语言表拆出独立文件、`DashDownload` 非必要项失败改用异常过滤器、`DownloadConfig` 改为 record（派生配置以 `with` 副本承载，消除共享引用副作用）、测试补挂 `HttpStub` 集合定义。

### 构建

- 程序集版本与本节对齐：`Directory.Build.props` 的 `Version` 2.2.1 → 2.2.2，启动横幅与文件属性中的版本号随之更新。
- WebUI 锁文件重算：`vue` 跟随 `rc` 标签 3.6.0-rc.9 → 3.6.0-rc.10，直接依赖声明不变。

### 已知问题

- **空间动态（`spaceDynamic{mid}`）当前不可用**：获取动态列表所依赖的接口尚未找到稳定可用的形态，抓取阶段返回 `412 (Precondition Failed)`，报错形如 `[错误] 失败：Response status code does not indicate success: 412 (Precondition Failed).`；同一环境下空间投稿、合集与普通视频解析/下载不受影响。功能入口保留，待接口确定后修复（[#2](https://github.com/KaiHuaDou/BBDownNext/issues/2)）。

## [v2.2.1]

### 新增

- **纯函数测试补充**
    - `HttpTransfer`：重定向逐跳跟随，只认「服务器要求继续」的状态码（300 多选与 304 不算）、目标不在信任列表即在发出前中止、相对 `Location` 按当前跳解析、303 切换为 GET、跳数上限。
    - `HTTPUtil`：`GetWebLocationAsync` 手动逐跳（含跳数上限）与 `TruncateForLog` 的截断边界。
    - `DanmakuUtil`：`ParseXml` 对空响应返回 `null`（无弹幕）、弹幕模式映射（滚动 / 顶部 / 底部 / 逆向 / 高级 / BAS）、字号与时间戳解析、颜色脏数据回落（超 `int` 上限、负值按 24bit 掩码）。

### 修复

- Cookie 主动续期在没有可用凭据时返回空串，此前会用它覆盖本次运行实际使用的 Cookie：命令行 / GUI 传入的 SESSDATA 被清成空后，后续请求全部退化为未登录；现在只在续期确实拿到非空 Cookie 时才替换（@yanagiragi）。
- `--save-archives-to-file` 的归档记录读写失败只告警：磁盘满 / 只读盘 / 受控文件夹访问不再把已完整下载并混流的分 P 记为失败。
- 服务器的 aid 超出 BV 编码区间时按「没有 BV 号」处理：`<bvid>` 占位符与混流元数据回落为空串，该分 P 不再因编码异常失败。
- 修复 XML 弹幕下载失败：`comment.bilibili.com` 的 XML 端点无视 `Accept-Encoding` 协商、强制返回 deflate 压缩内容，而通用下载器为媒体流关闭了自动解压，压缩原始字节落盘后解析失败；弹幕改经带自动解压的 HTTP 通道获取，不再走通用下载器（使用 aria2c 下载时同样适用），空响应视为没有弹幕，不再误报解析失败（[#4](https://github.com/KaiHuaDou/BBDownNext/issues/4)）。
- FLV 链路补上弹幕下载：此前 FLV 源不产出弹幕文件，现与 DASH 链路一致按内容选项下载与解析。

### 安全

- serve 请求体 `Area` 收口为白名单（`hk` / `tw` / `th`，大小写不敏感，其余回落空值）：该字段是请求契约里唯一会被逐字拼进官方 playurl query 的字段，任意文本不再能注入 query 参数。
- 携带 Cookie 的请求经重定向跳转时逐跳过凭据门：`AppHttpClient` 关闭自动重定向（自动跟随会把 Cookie 头原样带到重定向目标，门禁只覆盖首跳），带凭据请求改由凭据门手动逐跳跟随，目标不在信任列表即中止；短链展开（`GetWebLocationAsync`）不带凭据，手动跟随不受信任列表限制。
- 关闭自动重定向对 `AppHttpClient` 的全部调用方生效：不经凭据门的 gRPC 查询（`HTTPUtil.GetPostResponseAsync`）与扫码登录的提交、轮询请求同样不再自动跟随重定向，收到 3xx 时按各自的响应处理继续（gRPC 查询交回响应体，扫码登录按状态码解释），端点返回重定向时不再被静默跟进。

### 变更

- 混流产物落盘后把文件最后修改时间设为该分 P 的发布时间（`PubTime > 0` 时设置，失败仅记 debug 日志），文件管理器与媒体库按发布时间排序（@ayanamist）。
- 命令行入参首尾的空白与换行（`\r` / `\n` / `\t`）统一清理后再解析：从终端或网页复制命令时带入的填充不再拼进 URL 与文件名模板（@ayanamist）。
- 合集 / 系列条目去重与分 P 选中集判定改用 `HashSet`（`Ordinal` / 值等值），不再对每个条目做一次线性扫描；选轨优先级查表统一按不变文化转大写（`ToUpper` → `ToUpperInvariant`）。
- 超长响应的 debug 日志只记录前 8192 字符并标注原文长度（全量数据已有 `debug_*.json` 落盘兜底），playurl / 弹幕等大响应不再刷爆 `--debug` 日志。
- `HTTPUtil.StreamHttpClient` 与 `LiveSegmentWriter.SilenceTimeout` 去掉可替换的 setter：唯一消费方 `LiveSegmentWriter` 同时做网络与文件 IO，不在离线测试范围内，这两个替换口无人使用。
- 删除 `HTTPUtil.SendRawAsync` 与 `HTTPUtil.GetWithRangeAsync`：仓库内无调用方。两者是 `BBDown.Core` 的 public 方法，插件以源码方式引用该库，删除后插件侧不可再使用。
- 插件侧的请求头行为随之改变：直接使用 `HTTPUtil.AppHttpClient` 的请求不再自动跟随重定向，收到 3xx 时由调用方的状态码处理决定去留（`BBDown.DRM` 取公钥与 license 的请求走此路径，`EnsureSuccessStatusCode` 遇 3xx 即失败）；经 `HTTPUtil.GetWebSourceAsync` 等入口发出的请求不受影响。

### 构建

- 程序集版本与本节对齐：`Directory.Build.props` 的 `Version` 2.0 → 2.2.1，启动横幅与文件属性中的版本号随之更新。
- NuGet 依赖升级：`Avalonia` 及 `Avalonia.Desktop` / `Avalonia.Fonts.Inter` / `Avalonia.Themes.Fluent` 12.1.2 → 12.1.3；`Downloader` 5.9.6 → 5.9.8。
- WebUI 依赖升级：`vite` 8.3.0 → 8.3.1；`jsdom` 30.1.0 → 30.1.1；`vitest` 5.0.1 → 5.0.2；`@types/node` 26.6.2 → 26.6.3；pnpm workspace 开启 `autoDedupe`。

### 已知问题

- **空间动态（`spaceDynamic{mid}`）当前不可用**：获取动态列表所依赖的接口尚未找到稳定可用的形态，抓取阶段返回 `412 (Precondition Failed)`，报错形如 `[错误] 失败：Response status code does not indicate success: 412 (Precondition Failed).`；同一环境下空间投稿、合集与普通视频解析/下载不受影响。功能入口保留，待接口确定后修复（[#2](https://github.com/KaiHuaDou/BBDownNext/issues/2)）。

## [v2.2.0]

### 新增

- **文集 / 空间图文 / 空间音频 / 空间动态 / 单音频下载**
    - 文集：`https://www.bilibili.com/read/readlist/rl{id}`（简写 `rl{id}` / `readlist{id}`），逐篇复用专栏导出链路产出 Markdown，落在 `工作目录/文集名/` 下。
    - 空间图文投稿：`https://space.bilibili.com/{mid}/upload/opus`（简写 `spaceOpus{mid}`），拉取动态流仅提取图文动态（`MAJOR_TYPE_OPUS`），逐条导出 Markdown，落在 `工作目录/UP 名/` 下；接口带 WBI 签名与 buvid3，未登录被风控时提示登录后重试。
    - 空间动态：`https://space.bilibili.com/{mid}/dynamic`（简写 `spaceDynamic{mid}`），按动态类型分发：图文动态导出 Markdown、视频动态（`MAJOR_TYPE_ARCHIVE`）复用视频管道下载（`-g` / `-W` 等选项对视频项全部适用）、转发动态取原动态按其类型处理；直播 / 剧集更新等其余类型跳过，逐条失败继续（末尾汇总抛出）。
    - 空间音频投稿：`https://space.bilibili.com/{mid}/upload/audio`（旧版 `/audio` 页同义，简写 `spaceAudio{mid}`），新增音乐域（`BBDown.Core.Music`）经 music-service 接口逐条下载音频流（web 端恒 192K）与歌词 `.lrc`；付费 / 大会员曲目未登录时下载试听片段并提示；逐条失败跳过，末尾汇总抛出。
    - 单音频输入：`https://www.bilibili.com/audio/au{au_id}` 或简写 `au{au_id}`，下载该条音频（含歌词 `.lrc`），CLI / serve / GUI 三端一致支持。
    - `ResourceId` 新增 `ReadList` / `SpaceOpus` / `SpaceAudio` / `SpaceDynamic` / `Audio` 子类型（规范串 `readlist{id}` 等可经 serve API 往返）；`ContentMode` 新增 `Audio` 与 `Mixed`（空间动态混合域，内容字符无失效提示）；GUI / WebUI 的 URL 识别与任务类型标签同步。
    - GUI（桌面端）对文集 / 空间图文 / 空间音频 / 空间动态输入支持功能性下载：执行统一经 `WorkerDispatcher`（与 CLI / serve 同一分发点），b23 短链先展开再识别形态；`TaskKind` 精简为视频 / 直播两类（直播保留独立会话注册供停止按钮）。
    - serve 空间动态任务（`Mixed` 模式）同样构造事件流上下文，视频项的进度经事件流正常回发。
- **纯函数测试补充**
    - `SsrfGuard.IsPrivateAddress`：覆盖私网各段 / CGNAT / 基准网络 / 多播与保留段 / 受限广播 / IPv4-mapped IPv6 / 公网白名单共 31 个用例。
    - WebUI：任务状态映射新增「错误文案含『已取消』但无结构化字段时判为失败」回归用例；`maxRetry` 新增负数、小数、NaN 兜底用例。
    - 本次新增纯函数全覆盖：`InputResolver.TryDispatch`（集合 URL / 简写 / 视频与合集形态不误吞 / 非法输入拒绝；单音频 `au` URL / 简写 / 空间音频列表不误吞）；`ResourceId` 新类型规范串往返与前缀长度优先（`spaceOpus` 等长前缀不被 `space` 误吞，`au` / `av` 同长互不误吞）；`ContentSelector.ModeOf` 全类型矩阵（含 `Audio` / `Mixed`）与 `ContentMode.Audio` 的失效提示；`SpaceOpusDownload.TryGetOpus`（`MAJOR_TYPE_OPUS` 提取 / 非图文类型拒绝 / 结构缺失拒绝，`OpusItem` 与该方法改 internal 以便测试）；`SpaceDynamicDownload.TryResolveItem`（图文 / 视频 / 转发分发与转发深度上限，`DynamicItem` 同改 internal 以便测试）；`AudioDownload.ResolveExt`（扩展名推断与 `.m4a` 兜底）；WebUI `urlDetector` 单音频标签用例。
- **合集 / 系列链接识别扩围**：识别 `medialist/play|detail/ml{id}` 老版分享链接（ml 号即 biz_id）、`channel/collectiondetail` / `channel/seriesdetail`（带 `sid=` 参数）、空间 `lists/{sid}/` 尾斜杠容错三种新形态；CLI（`InputResolver`）与 GUI / WebUI（`UrlDetector`）三端同步识别与标签；合集 / 系列链接的 query 参数缺失或非数字时报可读异常（原为 `FormatException`）。

### 重构

- **执行域统一分发**
    - 新增 `WorkerDispatcher`（`BBDown.Core/Pipeline/`）作为资源类型 → 执行器的唯一分发点：CLI（`Program.RunApp`）与 serve（`TaskWorker`）共用，直播 / 专栏 / 文集 / 空间集合走独立链路，其余走视频下载管道。
    - CLI 移除 `RunApp` 顶部的 `OpusInputResolver` / `LiveInputResolver` 字符串早分流，改用纯字符串探测 `InputResolver.TryDispatch`（新 partial 文件 `InputResolver.Dispatch.cs`）；serve 删除 `TaskWorker` 内重复的 switch 分发。
    - `TaskWorker.ContentModeOf` 提升为 `ContentSelector.ModeOf(ResourceId)`，CLI 与 serve 共用同一内容适用域判定。
- **serve 任务执行链（无用户可见行为变化）**
    - 删除 `TaskQueue` 包装层：`TaskStore` / `TaskWorker` 直接持有执行队列 `Channel` 的读写端，`TaskEnvelope` 移至 `TaskStore.cs`。
    - `DownloadTask` 新增 `Scope`（构造时定格 `ResourceId` 规范串），替换各处每次调用的 `ResourceIdJsonConverter.Format` 字符串分配。
    - `TaskSocketHub` 拆分：连接生命周期与帧收发留在 `TasksSocket.cs`，转发与广播泵移入 `TasksSocket.Forward.cs`，帧记录移至序列化上下文文件。
    - `BBDownServer.SetUpServer` 拆出限流注册（`AddServeRateLimiting`）与请求管线装配（`ConfigurePipeline`）两个方法。
- **工程升级与现代化**：目标框架 .NET 9 → .NET 10（SDK 10.0.401，`LangVersion=preview`，Win7 兼容构建 TFM 同步 `net10.0-windows`），启用 C# 15 集合表达式容量形式（`[with(n)]`）；`.editorconfig` 重组对齐 Visual Studio 默认模板（新增 static 字段命名规则与格式规则）；`DownloadTask` / `QueueRunner` / `ContentOption` 私有字段改用 C# 14 `field` 关键字自动属性；测试项目补 `TestingPlatformDotnetTestSupport` 使 `dotnet test` 经 MTP 集成；WebUI 依赖升级（vitest 5 / vite 8.3 / unocss 66.10.2）且 `test:unit` 改 `--run`。

### 修复

- GUI 配置与队列文件改为原子写入（同目录临时文件 + 原子替换）：写入途中崩溃或断电不再损坏既有文件，恢复队列与用户配置不会被静默清空。
- GUI 关闭窗口时已完成任务不再被误存为未完成：执行器退出码先于 UI 回投落位，已返回的任务不进入恢复队列，下次启动不会重复下载。
- GUI 队列调度收尾竞态：调度标志复位与滞留重查收拢到 UI 线程执行，关窗后标志不再永久卡死，极端时序下入队任务不再永久滞留；恢复队列启动后直接拉起调度，不再静滞在等待列表。
- serve 停止端点与任务收尾的并发竞态：取消源统一经任务对象的 `Cancel` / `DisposeCts` 串行化，不再抛 `ObjectDisposedException` 导致 500。
- serve 任务收尾段整体兜底，收尾异常不再击穿后台执行器的聚合等待拖垮消费者；完成回调（CallBackWebHook）在服务器关停中断重试等待时静默放弃，不再上抛。
- WebUI 任务取消态判定改用结构化 `isCancelled` 字段，不再解析错误文案：含「已取消」字样的普通失败不再被误判为取消。
- 内嵌 WebUI 的 SPA 入口 `index.html` 加 `Cache-Control: no-cache`，升级后不再因浏览器缓存旧入口而引用已下线的旧资源。
- serve 队列满 / 认证失败超限的 429 响应补 `Retry-After` 头（与限流窗口一致），客户端可按统一语义退避。
- `DownloadTask` 任务状态与成败标志同存一个原子整数，收尾一次落位，查询不再读到「已结束但成败标志未落位」的中间快照。
- 分 P 选择串（`--pages` / serve 的 `Pages`）设长度与 token 累计上限，选中列表日志截断，超长输入不再放大 CPU / 内存与日志行。
- DRM 插件 license / 公钥响应改经 `HttpTransfer` 有界读取（64 MB），插件不再有无界 `ReadAs*Async`。
- 事件转发器（`forwarders`）所有权竞态：最后订阅者离开与新订阅交错的瞬间，旧转发循环收尾会误删后注册的转发器条目，可能并行跑两个转发器、重复推事件/快照帧；收尾改按「槽位仍是自己的 cts」校验后摘除（与 `LiveSignal.Unregister` 同范式）。

### 安全

- 文件名模板 `<res>` / `<fps>` / `<dfn>` / 编码等服务器可控占位符与 `Page` 的 aid / cid 统一过 `GetValidFileName`：镜像站 / `--insecure` 下对端下发含分隔符或 `..` 的值被转义，产物无法穿越工作目录。
- 业务日志统一单行化（CR / LF 替换为空格），接口 `message` 的控制字符（ANSI 转义等）在 `ReadApiError` 统一净化，服务器可控文本不再能伪造日志行。
- serve 回调地址（CallBackWebHook）私网过滤补齐保留段 `240.0.0.0/4` 与受限广播 `255.255.255.255`。

### 变更

- 内部 API：`TaskStore` 构造参数由 `TaskQueue` 改为 `ChannelWriter<TaskEnvelope>`，`TaskWorker` 由 `TaskQueue` 改为 `ChannelReader<TaskEnvelope>`；`DownloadTask` 的取消源不再对外直接 `Dispose`。
- 进度采样由每秒 5 次提升到 8 次，与 CLI 进度条渲染帧率一致；`ProgressSampler` 采样回调改为必传（内部 API），删除无回调时只记录不采样的分支。
- `docs/API.md` 任务时间戳措辞改为「UTC 纪元，与时区无关」；README Docker 示例补 `--work-dir /downloads`，挂载目录不再形同虚设。

## [v2.1.1]

### 新增

- **serve 任务受理模式（enqueue / start）**
    - 提交即执行与入队暂停分离：`POST /api/v1/tasks` 接受 `?mode=enqueue`，任务以 `Pending` 状态仅入暂停表、不立即执行；新增 `POST /api/v1/tasks/{id}/start` 将暂停任务投入执行队列（200 已启动 / 404 非暂停态 / 429 队列满）。`Pending` 成为 `DownloadStatus` 的独立状态，位于 `Queued` 之前。
    - `Pending` 任务不计入运行统计：`/running` 与 `/healthz` 的运行中计数均排除 `Pending`（尚未进入执行队列）。
    - 单任务删除扩展：`DELETE /api/v1/tasks/{id}` 同时清理已完成任务与 enqueue 暂停态任务（从暂停表移除并释放取消源）；运行中任务仍须先经 stop 端点取消。
    - `GET /api/v1/tasks/finished` 保留，返回已完成任务列表（与 v2.1.0 一致）。
- **工作目录校验**
    - 新增 `WorkDirException`（位于 `BBDown.Core`）：工作目录无效或不可写入时抛出，进程退出码 1 并打印原始文案（不含「请升级」误导语）。
    - `WorkSetup` 新增 `ValidateWorkDir`（创建并校验目录，失败抛 `WorkDirException`）与纯函数 `NormalizeWorkDir`（去空白、展开环境变量与 `~`、转为绝对路径，空输入返回 null）；`ResolveWorkDir` 复用二者。
    - serve 在启动时一次性校验 `--work-dir`，坏值直接报错退出（不再让每个任务在运行时失败）。
    - CLI 的 `--work-dir` 输入做 `Trim`，描述改为「设置下载输出目录」。
- **BBDown.WebUI（新前端，WIP）**
    - 内容字符勾选：提交区补齐 12 个内容复选框（音频 / 视频 / 独立封面 / 封面嵌入 / 弹幕 / 专栏图片 / 嵌入元数据 / YAML Frontmatter / 评论 / 全部评论 / AI 字幕 / 字幕），3 列网格布局对齐 GUI；`content` 字符串按 Core 规范顺序维护，专栏模式仅 `i` / `M` 生效，其余字符自然失效。
    - 任务类型标识：任务列表按规范 id 前缀显示资源类型（视频 / 番剧 / 专栏 / 直播 / 课程 / 空间 / 收藏 / 合集 / 系列 / 稍后再看），与 Core `ResourceId` 规范形态一致。
    - 提交拆为「加入并执行」与「加入队列」：后者经 `?mode=enqueue` 提交、`Pending` 状态可经任务项的「启动」按钮调 `startTask` 触发；任务列表状态栏新增 `Pending` 计数。
    - 状态层重写：`state/` 拆分为 `store`（全局状态）/ `types` / `snapshot`（事件流帧 → 视图模型归一）/ `taskView`（任务 → 视图模型，含 `ResourceId` 前缀识别）/ `connection`（WebSocket 订阅与重连）/ `actions`（提交 / 取消 / 移除 / 启动）/ `useTasks`（组合式封装），`useTasks.ts` 大幅瘦身。
    - 网络层：`api/client.ts` 的 `submitTask` 接受 `mode` 参数并新增 `startTask`；`api/ws.ts` 重构为显式状态机（connecting / active / reconnecting，无 `disabled` 降级态）；任务列表与完成态由 `taskList` 帧推送驱动，移除 REST 轮询；新增 `lib/storage.ts`（localStorage 读写封装，取代散落的 `localStorage` 直接调用）。
    - 事件流始终开启：选项面板不再接收 `interactive-available`（无关闭通道的概念），任务交互选项恒可点击；`lib/options.ts` 新增 `maxRetry`，`lib/format.ts` 修正 ETA 折算。
    - **内嵌 WebUI（`--webui`）**：`serve` 新增 `--webui`，在同一监听端口同源托管 BBDown.WebUI 的前端产物（dist 在 CI 构建并以嵌入式资源打进可执行文件），访问监听地址即可使用，无需单独部署前端或配置跨域；任意 `--listen` 端口均同源（前端以 `location.origin` 调用 API）；构建时未嵌入 dist 则启动告警并不托管前端。静态资源匿名放行（不触发 `--serve-token` 鉴权），CSP 在 `--webui` 启用时由 `default-src 'none'` 放宽至 `'self'` 族。

### 重构

- **GUI 代码拆分（无用户可见行为变化）**
    - 入口类 `Program` 由 `App.axaml.cs` 迁出为独立 `Program.cs`；新增 `GuiPaths.cs` 集中 `ExeDirectory`（配置文件 / 队列文件路径逻辑统一迁入）。
    - `MainWindow` 按职责拆分为分部类：`MainWindow.Download.cs`（单任务下载执行 `ExecuteTaskAsync`）、`MainWindow.Progress.cs`（进度 / ETA / 标题回投，含 `byIndex` 索引避免线性扫描任务列表）、`MainWindow.Tasks.cs`（任务列表刷新维护 `byIndex`）。
    - `QueueRunner` 执行循环拆入 `QueueRunner.Execute.cs`；`Concurrency` setter 调大时主动放行一个等待槽，使排队任务立即扩容而非等到有任务完成。`csproj` 的 `StartupObject` 改为 `BBDown.GUI.Program`。
- **文档与配置**
    - `ARCHITECTURE.md` 更新 GUI 文件树、新增 BBDown.WebUI 章节与 serve 任务状态机说明；`API.md` 同步 enqueue/start 与 `Pending` 状态、专栏导出、工作目录措辞；`README.md` / `docs/compared-to-upstream.md` 同步「下载输出目录」措辞。
    - 新增 `Settings.XamlStyler` 统一 XAML 格式化规则；`AGENTS.md` 移除一段过时的测试范围说明尾注。
    - 新增 `BBDown.Core.Tests/WorkDirTests.cs` 覆盖 `WorkDirException` / `ValidateWorkDir` / `NormalizeWorkDir`。
    - **正则收口**：下载初始态识别（`InitialStateRegex`）与 PCDN 主机识别（`PcdnRegex`）整合至 `BBDown.Core/Util/Utils.cs` 统一管理（改为 `partial` 源生成方法，调用点经 `Utils.` 引用）。

### 修复

- 通用异常出口（`MapExitCode` 兜底分支）移除「请升级到最新版本后重试」这句对所有错误都无意义的误导文案，仅打印原始消息（调试模式仍附堆栈）。
- 进度条比例钳制到 [0, 宽度]，时长 0 不再越界崩溃。
- 评论楼中楼按 Rpid 去重；多 P 收藏详情拉取失败记日志而非静默丢页；fav 去重改 `HashSet<Page>` 降为 O(1)。
- 账号探测缓存：探测异常时清除故障 Task，避免后续全部抓取反复失败无恢复。
- 直播分段写模式改 `FileMode.Create`，断流重试不再追加到旧段导致损坏；异常分支清理残缺段。
- 直播合并仅删成功合并段，可挽救分段不再被误删；编码候选消失时显式记录回退（避免静默混入异编码导致数据丢失）。
- 字面量 `Console.WriteLine` 改走日志层；`InputResolver` 正则未命中改可读错误、短链非重定向不再误报；`useIntlApi` 在归一化前捕获，ApiType 与实际抓取一致；`PageQueue` 进度分母用原始分 P 数；`Muxer` 死分支 `trackID=2` 统一 `trackID=1` 并清理章节临时文件；`DashDownload` 空 `CoverUrl` 不上报封面路径。
- aria2c 支持断点续传：目标已存在则跳过、`-c` 续传，`-x`/`--`-s` 受连接数约束不再无上限。
- b23.tv 短链在入口展开，直播 / opus 不再被误判为视频。
- DASH 音视频 / 背景音 / 角色音轨失败即时清理临时文件，且仅对成功角色发起后处理，避免以残缺文件覆盖原轨。
- FLV 混流捕获 ffmpeg 退出码，非 0 抛异常不再静默成功；混流失败清理残缺产物。
- FLV 片段并发上限受 `DownloaderAdapter.MaxRangeConcurrency` 约束，aria2c 连接数随之收敛。
- gRPC 响应 `using` 释放，避免句柄泄漏。
- GUI 队列调度丢失唤醒：无运行任务仍有等待任务时重查并重启调度，避免空队列卡死。
- opus 空段落仅当整项缺失才报错；SRT 正文转义换行 / 回车；速度除零回落 `0 B/s`。
- serve 任务 `SavePaths` 加锁并快照枚举，并发保存不再触发 `InvalidOperationException`。
- serve 任务 scope 统一：opus 多值 id 经 `ResourceIdJsonConverter.Format` 归一，任务查询 / 事件帧 / 启动取消按同一规范串定位，多值 id 不再漏判。
- MP4Box 元数据改走 `-itags <文件>` 通道：命令行形态是冒号分隔的 `name=value` 列表，值里的 `:`（视频页 URL、含冒号的简介）会被当成字段分隔符且 GPAC 未定义转义语法；改为临时文件后值按行读取，多值不再错乱，简介换行也得以保留。
- 字幕语言标识（`lan`）在产生处净化：此前直接拼进落盘路径，镜像站 / `--insecure` 下由对端控制的值可借 `..` 与分隔符把字幕写出工作目录。
- ASS 字幕不再被改名 `.srt`：目标扩展名沿用源文件（INTL 非 json 接口下发的是 ASS 成品），播放器可正常渲染。
- 文件名模板的 `<publishDate>` / `<videoDate>` 按不变文化格式化并净化：此前自定义格式串里的 `:` 按当前区域设置解析（部分区域设置下时间分隔符不是 `:`），产物路径随之漂移，含冒号的结果在 Windows 上还会让整条路径失效。
- 大会员网页兜底跟随 `--ep-host`：此前播放页地址硬编码官方域名，镜像站用户命中大会员限制时兜底会被重定向回可能不可达的官方站。
- 收藏夹翻页按实际返回量终止：此前按 `media_count` 折算的总页数翻页，计数畸形大或每页返回空时会把空页一路请求到底。
- INTL 番剧信息不再对响应体做 `\/` 字符串替换：`\/` 是合法 JSON 转义，提前替换会把原文里 `\\` + `/` 的组合错误归并。
- gRPC 请求 `Host` 头取目标地址：此前一处传死值，端点迁移即与 TLS 的 SNI 不一致。
- 取消 / 超时杀外部进程时连带子进程树，避免 aria2c / ffmpeg 派生的孙进程继续占用带宽与文件句柄。
- 工作目录环境变量展开支持 Unix 的 `$VAR` / `${VAR}`：`.NET` 原生的 `Environment.ExpandEnvironmentVariables` 只展开 `%VAR%`（Windows / Unix 均适用），不处理 `$VAR` / `${VAR}`；新增仅对 Unix 生效的最小替换，把 `$NAME` / `${NAME}` 换成对应环境变量的值（缺失则替换为空），不处理通配 / 命令 / 转义。此前该分支缺失，导致 Linux 下 `NormalizeWorkDir_ExpandsEnvironmentVariables` 未展开、被当成相对路径。

### 安全

- serve 免令牌时按 `Host` 头拒绝非回环请求：DNS rebinding 后攻击者页面发起的是「同源」请求，同源 GET 不携带 `Origin`，写端点的 Origin 校验覆盖不到读端点，只能按请求目标的 Host 判定；带令牌时跳过该校验以保留反向代理部署（此时认证才是边界）。同时修正了「rebinding 可由 Origin 判定拦截」的错误注释。
- 响应体读取统一设 64 MB 上限：此前被攻破的端点或 `--insecure` 下的中间人可用 gzip 炸弹 / 分块慢发打满进程内存。全库响应体读取收口到 `HttpTransfer.ReadBody*` 单一入口。
- 携带 Cookie 的请求逐跳校验重定向目标：此前 HttpClient 的自动重定向在库内部完成，凭据门只覆盖首跳，重定向到任意主机不受约束；改为手动逐跳后每跳均过 `IsTrustedCookieHost`，跳数上限 10（303 转 GET、307 / 308 保持原方法与请求体）。
- serve 认证失败记录超限改为按最后失败时间裁剪：此前整体清空，等于周期性重置攻击者的失败计数、放宽爆破限速。

### 变更

- 任务事件流改为始终开启：移除 `--no-interactive` / `-ni` 选项（事件流不再有关闭通道），任务列表与完成态经 WebSocket `/hubs/tasks` 的 `taskList` 帧推送驱动，WebUI 移除 REST 轮询与 `disabled` 降级态；交互选项（`--interactive-quality` / `--interactive-pages`）仍经事件流送达，无订阅者时回落非交互。详见 [API.md](./docs/API.md) WebSocket 事件流。
- 工作目录措辞统一为「下载输出目录」：CLI `--work-dir`、serve `--work-dir`，以及 README / API.md / ARCHITECTURE.md / `docs/compared-to-upstream.md` 的对应描述。

## [v2.1.0]

### 新增

- **serve 远程下载服务**
    - 任务队列化：任务受理即入队（`Status=Queued`），按提交顺序执行，`--max-concurrent` 控制真正并发的下载数（非串行），排队中任务可被停止端点取消。
    - 任务事件流：开启 `--interactive` 后经 WebSocket `/hubs/tasks` 实时推送任务消息、进度快照（200 ms 周期帧）与选项请求；`submitChoice` 帧可远程应答交互选项；HTTP API 的 `?token=` 查询参数仅限 WebSocket 握手路径使用。
    - 健康检查：新增 `GET /healthz`（进程存活与运行中任务数，匿名放行）。
    - 限流与加固：全局限流（60 次 / 分钟 / IP）、任务提交限流（10 次 / 分钟 / IP）、认证失败滑动窗口（每分钟超 5 次改返 429）、写端点 Origin 校验（CSRF）、WebSocket 每 IP 连接上限 5、请求体上限 1 MB / 请求头超时 15 秒、错误消息路径脱敏。
    - 任务类型扩展：支持直播（`LiveRoom`）与专栏（`OpusArticle`）任务提交，与音视频任务共用队列与并发闸门。
- **图形界面（GUI）**
    - 交互总线化：逐集确认 / 选轨经 `AskBus` 统一发布，CLI 控制台读输入应答、serve 经 WebSocket 远程应答，交互选项结构化（`id` / `label`），静态 `Interaction` 类退役。
    - 弹窗交互：选项区新增「逐集确认」「交互选清晰度 / 轨道」开关，交互请求在窗口内弹窗应答（多任务并发弹窗叠加），配置随队列持久化。
    - 进度阶段化：进度条消费阶段边界事件（分 P 切换 / 重下时重置剩余时间基准），任务行进度随下载阶段显隐。
    - 直播 / 专栏进度接入总线：直播录制经进度总线发布样本（时长 / 分段 / 清晰度 / 速度），GUI 以不确定进度条 + 详情文本展示；专栏图片按张数上报进度。
    - 选项区重组：登录独立成区；新增「内容选项」（分 P 选择 / 评论 / 弹幕 / 逐集确认 / 展示全部分 P / 试看）；原「选项」拆为「下载选项」、「高级选项」更名「解析选项」；「仅解析不下载」时禁用下载选项区。
    - 交互选项完整描述：选清晰度 / 选轨展示 Dfn / 分辨率 / 编码 / 帧率 / 码率 / 估算体积（按分 P 时长折算），逐集确认标注 y / n / a / q 含义。
- **下载与解析**
    - 请求凭据门：携带 Cookie 的请求仅允许发往 B 站官方域或用户显式配置的 host（`--host` / `--ep-host` / `--tv-host`），防止用户可控 URL（如 b23.tv 短链展开）将 Cookie 外泄第三方。
    - 每项独立重试：`--max-retry` 控制每个下载项首次尝试之外的额外重试次数（默认 3）；非必要项（字幕 / 封面 / 弹幕 / 背景配音 / 角色配音 / 评论）耗尽仅跳过该项，视频 / 音频 / 混流等必要项耗尽则该分 P 失败（分 P 互不影响）；三入口均暴露该选项。
    - mp4box 混流配音轨：`BuildMp4boxArgs` 在视频、主音频之后编入配音 / 背景音轨（与 ffmpeg 同序、字幕之前），Title 缺失回落 PersonName，二者相同不再重复写 artist 标签。
    - 并发直播录制：`LiveSignal` 改为按 `sessionId` 键控的注册表，同一进程内可并发录制多个直播间互不影响（CLI 房间号 / GUI 任务序号 / serve 任务 id 各自用同一标识停止对应录制）。
- **BBDown.WebUI（新前端，WIP）**
    - 前端脚手架：Vue 3 + Vite + TypeScript + Vitest（pnpm workspace，oxlint / oxfmt 静态检查、vue-tsc 类型检查），目标复刻 GUI 业务功能，尚未生产可用。
    - 业务复刻：对接 serve REST 快照轮询与 WebSocket `/hubs/tasks` 事件流（`--interactive`）——任务队列五态展示、下载目标识别、内容 / 下载 / 解析选项面板（serve 请求契约排除的字段禁用并标注原因）、任务提交 / 取消 / 移除 / 清空 / 继续、连接设置（地址与令牌 localStorage 持久化）；serve 未开 `--interactive` 时事件流降级禁用、状态仍由轮询提供。

### 修复

- 番剧发布时间解析在非公历 locale 下中断：`pub_time` 格式固定为公历 `yyyy-MM-dd HH:mm:ss`，`ParseExact` 改以 `InvariantCulture` 解析，不再受 CurrentCulture 默认历法（fa-IR / ar-SA 等）影响。
- serve 日志双打印：启动路径装配了两个控制台渲染器，业务日志输出两遍；现仅保留一个。
- serve 任务已下载字节数多轨并发回退：进度样本累计改由总线按任务维护，音视频轨并行下载时 `TotalDownloadedBytes` 不再来回跳动。
- aria2c 启动失败静默无提示：未安装 / 路径错误时 `Process.Start` 抛 `Win32Exception` 裸异常，现包装为含指引的可读错误。
- CI 测试结果上传缺日志：失败排查依赖 Testing Platform 的 `TestResults/*.log`，上传 artifact 补 log 文件（原仅 trx）。

### 变更

- **serve**
    - REST API 路径与方法重排：`/get-tasks*` 改为 `/api/v1/tasks*`；新增任务由 `POST /add-task`（恒 200）改为 `POST /api/v1/tasks`（202 受理 / 200 命中已有 / 400 输入非法 / 429 队列满）；删除已完成任务由 POST 改为 DELETE（`/finished`、`/finished/failed`、`/{id}`）；停止任务由 `/stop-task/{id}` 改为 `POST /api/v1/tasks/{id}/stop`。
    - 鉴权模型重构：默认免令牌即可调用，`--serve-token` 显式传入才启用强制鉴权（所有访问须带 `X-BBDown-Token` 头或 `?token=` 查询参数，缺失 / 错误返回 401）；HTTP API 不再接受 `?token=` 查询参数传令牌（防令牌进访问日志 / 历史，query 令牌仅限 WebSocket 握手路径）；未传入令牌时即使绑定非回环地址也仅打印警告、不再自动生成令牌；免令牌模式下认证 handler 返回 `NoResult` 而非 `Fail`，不再为每个请求输出「无效或缺失令牌」。
    - 请求契约加回交互式选项（`InteractivePages` / `InteractiveQuality`）与直播清晰度（`LiveQuality`），CORS 改为默认放行回环来源（非回环 `Origin` 仍被拦截）；凭据加载提示恢复（回退加载 cookie / token 时重新输出「加载本地 cookie / token...」）。
    - WebSocket `optionRequest` 帧演进：`options` 由字符串数组改为 `{ id, label }` 对象数组，并携带任务 `scope` 与回落选项 `defaultOptionId`；`submitChoice` 的 `choice` 即选项 `id`。
- **内部与构建**
    - 进度阶段句柄收窄：`ProgressBus.BeginStage` 返回 `IDisposable`，删除单实现接口 `IProgressScope` 与其无效 `Report` 成员。
    - 工作流事件收窄：删除 `IWorkflowContext`，任务事件队列统一为具体类 `ChannelWorkflowContext`（交互能力并入 `AskBus`）。
    - 直播状态行迁移：`LiveProgress` 由 Core 迁至 CLI 并改订阅进度总线（`BBDown.Core` 不再含控制台渲染组件）；直播进度样本 `Ratio` 恒 0，`Detail` 承载时长 / 分段 / 清晰度。
    - 交互选项描述统一来源：`TrackSelect` 提取 `DescribeVideo` / `DescribeAudio`，日志列表与交互选项共用同一格式化文本。
    - GUI 构建矩阵调整：win-x64 额外产出 Win7 兼容包（YY-Thunks / VC-LTL 静态消除 CRT 依赖，`SupportedOSPlatformVersion=7.0`），win-arm64 不构建 Win7 兼容版。
    - BBDown.WebUI lint 配置迁移 `.oxlintrc.json` → `.oxlintrc.jsonc`：保留的禁用规则逐条注明原因（与 AGENTS 约定 / 技术现实冲突），恢复代码已满足的规则（`switch-case-braces`、`prefer-template` 等 10 条）并补齐对应代码。
    - README 致谢列表按字母序重排并补齐依赖项。
    - 破坏性变更：直播录制 `LiveDownload.RunAsync` 第三参数新增 `sessionId`（会话标识），`LiveSignal` 改为键控注册表，原进程级单槽停录接口不再存在（调用方需传入唯一会话标识）。

## [v2.0.1]

### 新增

- 音频档位选择：新增 `--audio-quality` / `-aq`（逗号分隔的音质名或音质 id，如 `杜比全景声, Hi-Res 无损, 192K` 或 `30250, 30251, 30280`，写在前优先），覆盖默认「各通道最高音质」；音轨列表与选中音轨以音质名呈现（杜比全景声 / 杜比音效 / Hi-Res 无损 / 192K / 132K / 64K），杜比音效与杜比全景声按 `dolby.type` 区分；GUI 常用输入区新增「音频档位」项，serve 经 DTO 字段对齐透传；杜比 / Hi-Res 需登录大会员 Cookie，否则接口不下发对应轨道。同步移除 `Config.AudioQualities` 中 30250 死代码条目，单测改为走真实音频解析路径 `ParsePriorityList` 验证排序。

### 修复

- **解析与崩溃防护**
    - 番剧发布时间解析在非公历 locale 下中断：`pub_time` 格式固定为公历 `yyyy-MM-dd HH:mm:ss`，`ParseExact` 改以 `InvariantCulture` 解析。
    - 番剧播放信息解析兜底：网页源码匹配不到 `__INITIAL_STATE__` 或 epList 缺失 / 为空时给出可读错误，不再由 `JsonDocument` / `GetProperty` 抛晦涩异常。
    - 简写输入畸形崩溃：av / ep / bv / ss / md 等前缀后跟非数字或空串时改为统一可读错误，而非 `FormatException` / 越界；BV 号固定以 BV1 开头。
    - 课程与互动视频字段缺失崩溃：课程 `up_info` 缺失退化为空 UP 主信息、互动视频 `rights` / `is_stein_gate` 缺失按非互动处理。
    - 多处解析空引用：配音轨列表为空、章节看点 `toastText` / `start` / `end` 缺失、收藏夹分页元素生命周期、空间列表冗余字段等场景不再崩溃。
    - 分 P 解析不到轨道静默成功：接口正常但无音视频轨道（风控降级 / 字段变更）时，此前以退出码 0 收场导致脚本无法感知失败；现抛异常交外层重试并上报分 P 失败。
    - FLV 码率显示除零：分片时长未给（Dur 为 0）时跳过码率折算，不再显示 Infinity。
- **下载与混流健壮性**
    - 杜比视界探测可能无限等待：FFmpeg 缺失运行库时 `CheckFFmpegDOVIAsync` 的 `WaitForExit` 会卡死整段下载，现加 50 秒超时并在超时后杀进程；版本判定简化为 `libavutil >= 57`（FFmpeg 5.0+），正则只取主版本号。
    - 弹幕 / 字幕注入样式污染：弹幕正文写入 ASS 时未转义 `\ { }` 与换行、字幕正文未转义 `-->`，特殊字符会被当覆盖指令或时间轴分隔符；现分别转义后再写入。
    - aria2c 下载失败被静默吞掉：退出码非零未报错，下载实际失败却被视为成功；现显式抛出含退出码语义的异常（未知错误 / 超时 / 资源未找到 / 403 / 磁盘不足等）。
    - 重跑已存在文件误报失败：downloader 库对「目标已存在即跳过」以 Failed 状态送达但保留原文件，原判断只看 Completed 会误判失败；现锁定成功判定为「Completed 或 Failed 且文件仍在」，并补单测防止库升级后静默改判。
    - 直播合并产物静默丢段：合并产物远小于分段总和（< 90%）时判定数据丢失，保留全部分段并告警，不再覆盖输出。
    - 评论下载失败连累视频：评论抓取异常（网络层）只告警，不再中断本分 P 视频下载。
    - aria2c 6h 进程级兜底超时：防止子进程僵死长期占住并发槽，硬超时触发时杀进程并抛 `TimeoutException`，与用户取消（调用方 `ct`）区分语义。
- **serve 与 GUI**
    - serve 并发问题：重复提交同资源时释放新建任务的取消令牌避免泄漏；FLV 多片段并行采样时下载字节累计改用原子操作，避免进度丢失。
    - GUI 队列调度提前退出：无运行任务但仍有等待任务时继续调度，不再误 break。
- **安全与日志**
    - Cookie 粘贴空白导致认证静默失败：加载凭据时剥离首尾空白与换行符。
    - 归档记录校验逻辑反转：产物被删 / 记录路径为空 / 损坏行时正确视为未下载重新下，避免漏下。
    - 加固 gRPC POST 容错：`GetPostResponseAsync` 改为最多 3 次指数退避重试，仅对 `PlayView` / 弹幕视图等幂等只读查询生效；HttpClient 超时与 5xx 触发重试，非用户取消不再静默挂起。
    - player.so 异常返回降级：风控页 / 网络异常返回 HTML 而非 XML 时，`LoadXml` 抛 `XmlException` 被包成可读错误（可能触发风控），不再裸异常冒泡。
    - 调试日志凭据脱敏：`AppHelper` 的 App 端 gRPC 请求头经 `Redactor.Headers` 打码，authorization 等凭据不再明文进日志。
    - 文件名安全兜底：`GetValidFileName` 对纯点 / 空格串裁剪后为空时回退为 `_`，避免空文件名或以点结尾的非法产物。
    - Unix 可执行位校验：`FindExecutable` 在 Unix 上仅选择任意执行位置位的文件，避免 PATH 中同名但不可执行的文件被误选。
- **文档**
    - 修复 README 选项对照错误：`--full-comment` 对应 `-w O`（原误写为 `-g O`）。

### 变更

- 外部后处理（`--post-process`）配置由进程级全局改为按任务透传：路径随 `DownloadRequest` 流入，GUI 并发任务各自生效、互不覆盖；未配置时整体不启用。

## [v2.0.0]

### 新增

- 分片级重试：分片瞬态故障由 downloader 库退避重试（上限 5 次）并从断点续下，避免整 P 退避重下。
- FLV 分段并行下载：片段间并行（上限 4），且与片段内 downloader 并行连接合计不超过 32（原片段间串行）。

### 修复

- 修复下载进度条在混流阶段残留并改为只在下载时显示：进度条显隐由主媒体下载窗口信号驱动（进入音视频轨下载时显示，下载结束进入混流 / 封装时立即清行），封面 / 弹幕等附属下载不显示；采样空闲超时保留为兜底。
- 修复下载 403：downloader 适配层的下载请求缺失 `User-Agent` 导致 B 站 CDN 直接拒绝（403 Forbidden），补回 `User-Agent: Mozilla/5.0`，与旧下载头保持一致。
- 修复交互式输入被进度条覆盖：使用 `-iap` 逐集确认或手动选轨时，后台进度条持续重绘会覆盖 `[y/n/a/q]` 提示与用户输入；现交互读输入前暂停进度条渲染、读完后恢复（`Interaction` 新增 `BeforeRead` / `AfterRead` 钩子，CLI 的 `ProgressBar` 据此 `Suspend` / `Resume`）。
- 修复下载进度条与日志互相污染：进度条按退格增量重绘，日志紧跟其后会把光标推离行尾，下一帧把 spinner 字符打到日志行首；现写日志前先擦除进度条行（`Logger.BeforeWrite` 钩子，与直播状态行同机制）。

### 变更

- 进度采样由每秒 1 次提升到 5 次，速度显示按采样周期折算为每秒速率。
- 解析性能：播放器信息（player/v2）与拉流解析并行发起；WEB 自动档 playurl 由两次请求（qn 档 + 最高档）合并为单次最高档请求，每分 P 少一次 API 调用。
- 下载引擎整体替换为 Downloader 库（v5.9.5，AOT 兼容）：多线程分片与断点续传由库实现（续传元数据内嵌 `.download` 临时文件末尾，服务端内容变化自动删除重下），移除自研分片下载器与 `.bbdown.part` / `.bbdown.json` 清单；分片并发仍为 32，`--single-thread` 与 CMCC 域名强制单块。
- 下载性能：分片并发上限 32；字幕并行下载。

### 移除

- 移除 `BBDown.GUI.Tests` 测试项目：图形界面测试由独立 CI（`gui.yml`）覆盖构建，不再随主仓库测试运行；GUI 行为与下载能力不变。

## [v2.0.0-rc.2]

### 新增

- 图形界面扫码登录：弹出窗口支持 WEB / TV / APP 三通道扫码，凭据写入 `BBDown.data`，登录态显示昵称。
- 图形界面接通直播录制与专栏导出链路：任务执行按目标分流到直播 / 专栏（此前界面可识别但无法执行），运行中的直播任务提供「停止录制并合并」按钮（对应 CLI 的 Ctrl+Break 语义）。
- 图形界面队列持久化：关闭时保存未完成（等待 / 运行）任务到 `BBDown.GUI.queue.json`，启动时恢复为等待。
- 新增 `BBDown.GUI.Tests` 纯逻辑单元测试（目标识别 / 参数映射 / 状态转换器 / 任务队列，37 例）。

### 修复

- 修复 APP 接口请求头：`x-bili-metadata-bin` 的 access_key 由恒空改为登录 token，`authorization` 头仅在登录后发送。
- 修复图形界面 CI 产物缺失原生库：`gui.yml` 原先仅上传重命名的单文件可执行文件，丢失 AOT 单文件发布伴随的原生库（如 `libSkiaSharp`，文件名随依赖变化），现改为将整个发布目录打包为 zip 上传，确保发布的 GUI 可正常运行。

### 变更

- 图形界面任务列表展示解析出的视频标题（替代裸 URL），落盘文件路径写入日志；运行中显示实时速度与剩余时间。
- 图形界面队列状态栏拆分为等待 / 运行 / 成功 / 失败 / 已取消计数；日志区改为 ListBox 虚拟化渲染并新增「导出日志」按钮。
- 图形界面登录态探测覆盖 WEB / TV / APP 三类凭据（TV / APP 登录后不再误显示「未登录」）。
- 登录编排重构：抽取 `WebCredentialAsync` / `TvCredentialAsync` / `AppCredentialAsync` 与 `GenerateQrPng`，成功返回凭据数据由调用方处置（GUI 落盘复用，CLI 行为不变）。
- 外部后处理触发改为全轨调起：`--post-process` 配置后对所有 DASH 轨发起后处理，是否加密由处理方自行判断（退出码 0 且无产物视为无需处理）；主程序移除 playurl 加密标记解析（`widevine_pssh` / `bilidrm_uri`）与轨道 `IsEncrypted` 字段。
- 图形界面适配后处理：常用输入区新增「后处理程序」路径项（含文件选择），随配置持久化，任务执行前按快照配置 Core 后处理通道，留空则不启用；下载能力与 CLI 的 `--post-process` 一致。
- 新增 `Plugins/BBDown.Sample` 后处理示例插件（协议最小实现与模板：复用主程序源生成器上下文解析请求 JSON，自带独立构建配置、中央包管理与协议契约测试，演示「无需处理」语义；`Plugins/` 目录忽略规则开特例）；`PROTOCOL.md` 与 `ARCHITECTURE.md` 的参考实现改为内置 Sample，不再引用独立插件仓库。
- 图形界面由 WPF 迁移至 Avalonia：界面文件由 xaml 改为 axaml（`MainWindow` / `App` / `Theme`），目标框架 `net9.0-windows` 改为 `net9.0`，移除 `Ookii.Dialogs.Wpf` 依赖、改用 Avalonia 原生 `StorageProvider` 与 `TaskDialog` 等价能力，启用 AOT 单文件发布（`PublishAot`、不变全球化、Fluent 主题裁剪根保护）；配套 BBDown.Core / Cli / Serve 做 AOT 友好调整（移除冗余 using、字符串比较改 `StringComparison.OrdinalIgnoreCase`）。界面修复：日志区改用 StackPanel 物化并修正普通行前景色（深色下不再黑字不可见）；内容复选项勾选态接入 `INotifyPropertyChanged` 以反映默认值变化；移除按钮移入任务项（运行中显示取消、其余显示 X）；状态文字全状态显式着色（修正等待中黑字不可见）；按钮放大、Expander 充满、日志与队列等宽。
- 图形界面独立 CI（`gui.yml`）构建矩阵由仅 Windows 扩展为 Windows / macOS / Linux 三平台（各 x64 / arm64，Linux 仅 glibc 不产 musl）；因 AOT 强制自包含，移除框架依赖（fd）产物，统一发布自包含 AOT 单文件。
- 弹幕 `.ass` 文件头的 `Script Updated By` 地址由 `nilaoda/BBDown` 改为 `KaiHuaDou/BBDownNext`。
- 示例插件 `Plugins/BBDown.Sample` 测试迁移到 Microsoft Testing Platform（MTP）：测试项目由 VSTest 改为 MTP 原生运行器（`UseMicrosoftTestingPlatformRunner` + `TestingPlatformDotnetTestSupport`），包引用换为 `xunit.v3` 4.0.0 + `Microsoft.Testing.Extensions.CodeCoverage` 18.10.0 + `Microsoft.Testing.Extensions.TrxReport` 2.3.3，与主仓库测试栈版本一致。

## [v2.0.0-rc.1]

### 新增

- 图形界面窗口尺寸与位置记忆：关闭时保存（最小化时按还原边界），启动时经虚拟屏幕范围校验后恢复，显示器变更后窗口不再落在屏幕外。
- 图形界面支持拖放输入：拖拽文本（如视频链接）到窗口即填入下载目标。
- 图形界面任务列表按状态着色（运行蓝 / 成功绿 / 失败红 / 取消灰），运行中任务可内联单独取消；队列状态栏实时显示等待 / 运行 / 完成计数，「移除」按钮仅在选中等待中任务时可用。
- 图形界面新增「打开输出目录」按钮：工作目录无效时回退打开 exe 所在目录。

### 修复

### 变更

- 图形界面日志区由 TextBox 改为 RichTextBox：逐行追加、错误行红色高亮、按段落数控制上限；勾选「调试」自动展开日志区。
- 图形界面文件 / 目录选择与错误提示统一改用 `ookii-dialogs-wpf`（`VistaFolderBrowserDialog` / `VistaOpenFileDialog` / `TaskDialog`），替代 Win32 旧对话框与 MessageBox。
- 图形界面样式抽取至 `Theme.xaml` 集中定义（字段标签 / 输入框 / 复选框行 / 操作按钮四类），窗口改为固定初始尺寸 1120×820（保留最小尺寸）。
- 图形界面分 P 间隔与评论条数失焦校验非负整数（无效回退上次有效值）；勾选「仅解析」时禁用下载内容 / 弹幕格式 / 评论格式选项，避免无效配置误导；常用输入框补 ToolTip 说明。
- 内部架构重构：下载处理层（下载管线、媒体下载、混流、DRM、直播、登录、工具）从 BBDown（CLI）下沉至 BBDown.Core，CLI 项目仅保留命令行解析、serve 模式与交互渲染；下载域模型统一归入 `BBDown.Core.Download` 命名空间，命名空间依赖调整为单向无环；对应测试迁移至 BBDown.Core.Tests。用户可见行为不变。
- 日志输出目标可注入：新增 `Logger.Output` 委托，null 时写控制台（含颜色与 `BeforeWrite` 钩子），GUI 等无控制台宿主可替换为自定义输出（如窗口日志区），`BeforeWrite` 仅对默认控制台路径生效。
- 交互式下载（逐集确认、手动选轨）抽象为 `Interaction.AskLine` / `AskIndex` 回调，CLI 默认读控制台，无控制台宿主返回 null 时按「不交互」回落处理。
- `--user-agent` 由进程级全局改为请求级：经 `WorkSetup.ResolveConfig` 落入 `AppConfig.UserAgent`，空串回落进程级默认；并发任务各自生效，不再共享全局（删除 `HTTPUtil.SetUserAgent` 与 Program 中的全局设置）。
- 图形界面改为直接引用 BBDown.Core 下载库：不再以子进程调用 BBDown.exe，移除 BBDown.exe 路径选择与自动检测界面（BBDown.GUI 独立运行，无需额外的 BBDown.exe）；任务日志经 Core 日志回调进入窗口日志区，仍按级别着色；下载能力与 CLI 一致。
- 图形界面直播清晰度下拉补齐杜比 / 4K / 2K 档位（此前仅 5 档），档位列表改以 Core `LiveQuality` 为单一来源。
- 下载内容字符 m 由「混流元数据」改称「嵌入元数据」，与「封面嵌入」（C）措辞对齐；内容字符、API 通道、弹幕/评论格式等选项列表改为由 Core 枚举/表单一来源生成（GUI 与 CLI 帮助一致），内容字符规范顺序统一为 a v c C d i m M o O S s。
- 内部重构：`DownloadUtil` 拆分出独立的 `DownloadConfig`（配置类）与 `PartDownloader`（分片续传执行层），`HTTPUtil` 拆分出独立的 `Redactor`（日志脱敏），单文件行数回落至约定上限（384 行）以内，用户可见行为不变。
- 安全：DRM 解密密钥（`--drm-key`）纳入日志脱敏——调试日志的运行参数快照清空 `DrmKeys`，无效条目告警打码 key 部分，自由文本脱敏规则扩展覆盖 `drm_key` / `drm-key` 键值对。
- 外部后处理插件架构：新增 `--post-process <exe>`，下载完成后带加密标记的轨道文件交由外部进程处理，成功产物替换原文件参与混流；进程不可用或处理失败时静默保留原文件（加密流照常输出）。主程序不再内置解密能力，原密钥选项与图形界面输入项移除，密钥与加密信息均由外部进程自行获取管理。

## [v2.0.0-beta.2]

### 新增

- 多 P（总集数大于 1）且开启元数据混流（`-m`）时写入分 P 序号与总集数：FFmpeg 容器写 `track` / `track_total` 元数据，MP4Box 容器写 `tracknum` 元数据（`x/N`）。
- 稍后再看列表新增纯 `watchlater` 字符串入口：直接输入 `watchlater`（忽略大小写）即按整个列表下载（此前仅支持 `/watchlater/` 等 URL 形态）。

### 修复

- serve 模式解析与播放信息获取接入取消令牌：`InputResolver.ResolveIdAsync` / `ChapterMeta.FetchPlayerV2Async` 补 `CancellationToken` 并沿调用链贯通，服务器关停（Ctrl+C）可中断排队中的任务解析与播放信息请求，不再悬挂。
- SSRF 防护补漏：回调地址校验对 IPv4-mapped IPv6（如 `::ffff:169.254.169.254`）先归一化为 IPv4 再判定私网，云元数据 / 内网地址不再绕过过滤。

### 变更

- 图形界面单文件发布启用压缩与原生库自解压，发布工作流补充 checkout 步骤。
- FFmpeg 混流时视频简介元数据键由 `description` 改为 `synopsis`（MP4 容器映射为 `ldes`）。
- 混流选项改为 `--mux` / `-m` 单值枚举：`none`（不混流）/ `mpeg4`（FFmpeg 混流为 MP4，默认）/ `mp4box`（MP4Box 混流）/ `mkv`（FFmpeg 混流为 Matroska，视频 `.mkv` / 纯音频 `.mka`），取代 `--skip-mux` 与 `--mp4box` 两个布尔开关；图形界面同步改为「混流方式」下拉框。
- serve 任务标识改为 `ResourceId` 规范字符串：`DownloadTask` 的 `Aid`（字符串）字段更名为 `Id`，JSON 序列化为规范编码（如 `season2539`、`av170001`、`fav100_200`）；`/get-tasks/{id}`、`/remove-finished/{id}`、`/stop-task/{id}` 路径参数使用同一编码。旧版「裸 AID 数字」路径与 `Aid` 字段废弃。
- 下载内容字符 `C` 由「封面混流」改称「封面嵌入」，CLI 帮助文本与图形界面同步更新。

## [v2.0.0-beta.1]

### 新增

- DRM 解密支持：默认解析 playurl 中的 DRM 信息（`is_drm` / `drm_type` / `bilidrm_uri`），新增 `--drm-key` 直接传入解密密钥（`kid:key` 或纯 `key`，hex / base64 均可，可多次）。bili_drm 通道提供匹配 key 时自动解密后混流；未提供 key、Widevine 通道或解密失败时明确提示原因并**保留加密文件**（原始 `.m4s` 不删除，路径打印在日志中）。不内置 SPC/CKC 协议逆向，key 仅由用户提供。
- 图形界面 BBDown.GUI（WPF，仅 Windows）：单窗口封装命令行下载——子进程调用 BBDown.exe（stdout / stderr 重定向到日志区，按系统代码页解码，行带 `[任务N]` 前缀）；下载内容按 CLI 字符集（a / v / c / C / d / i / m / M / o / O / S / s）全量 CheckBox 配置，其余选项（布尔、输入、高级）与 CLI 参数一一对应；任务队列支持多任务排队与并发控制（1–8，运行中可调），「执行」与队列任务共享并发池；BBDown.exe 启动时自动检测（exe 同目录 → PATH，也可手动选择或自动检测）；面板选项随 exe 便携保存（`BBDown.GUI.config.json`，不保存 url 与队列）。
- HDR Vivid 画质档位：登记 qn=129（APP 端档位），APP 通道解析出的 HDR Vivid 轨道不再被当未知清晰度丢到排序末尾；APP playurl 请求能力位加 16384（HDR Vivid）。
- 播放信息失败可读报错：playurl 返回非 0 code（-400 / -404 / -352 等）时直接提示具体原因，风控（-352）额外建议稍后重试或补充已登录 Cookie，不再静默解析出空轨道。
- 收藏夹 / 稍后再看列表容错：单个视频被删除或触发风控时跳过该视频继续下载其余分 P（`Ctrl+C` 仍立即终止），列表分页整页失效时不再死循环。
- 交互选清晰度跨重试保留：DASH 手动选择的视频 / 音频轨序号与 FLV 选择的清晰度在下载失败重试时沿用，不再静默回落默认第 0 条轨道。
- 仅音频内容集（内容不含 v）时，评论区与字幕文件随产物改落 `.m4a` 基底，与混流产物扩展名一致。
- CLI 新增短选项：`-va` / `-aa`（视频 / 音频升序）、`-P`（允许试看）、`-L`（混流音频语言）、`-C`（cookie）、`-cwd`（工作目录）、`-c`（配置文件）。
- 未提供 Cookie 下载时自动补充 `gaia_source=pre-load` 参数（videostream_url.md 要求，缺失可能触发 v_voucher 风控）。

### 修复

- 修复图形界面任务执行崩溃：调度在后台线程读取界面控件（BBDown.exe 路径）触发跨线程异常，现经 UI 线程读取。
- 修复图形界面子进程日志乱码：BBDown.exe 按系统控制台代码页输出（中文系统为 GBK），读取端不再强制 UTF-8。
- 图形界面无法识别的下载目标不再进入队列；空队列点击「开始队列」仅提示队列为空，不再显示「调度已启动」。
- 修复弹幕颜色值超出 int 范围（8 位 ARGB）时弹幕解析中断，现跳过无效值并记日志。
- 修复 WBI 签名对已编码值二次编码：值含 `%XX` 时不再重复编码（否则 `%` 变 `%25` 与线上签名不符），未编码值仍按官方算法编码。
- 分 P 间隔（`--delay-per-page`）调整：首个分 P 与评论下载不参与等待，间隔仅在分 P 之间生效。
- 图形界面 UI 线程未处理异常不再直接崩溃退出：记录错误日志、提示后正常关闭。
- 图形界面全部取消勾选下载内容时显式传 `--get ""`（此前回落默认内容集导致全量下载）。

### 变更

- 图形界面：任务列表条目超长自动换行；选项布局调整（下载内容三列、常用输入整行化、任务列表宽度与日志高度可用分隔条调节、日志可用折叠完全隐藏、Aero 主题）；新增独立 CI（`gui.yml`：Windows 单文件自包含发布并上传产物，可手动触发追加到最新 Release），主 CI 不再构建图形界面。
- 图形界面 CI 构建矩阵扩展：`gui.yml` 增加 `win-arm64`，每个架构分别发布 framework-dependent（不含运行时）与自包含（sc，含运行时）双产物并上传。

## [v2.0.0-alpha.3]

### 新增

- 稍后再看列表下载：输入 `https://www.bilibili.com/watchlater/`、`https://www.bilibili.com/watchlater/#/list`、`https://www.bilibili.com/list/watchlater` 等地址时，把整个稍后再看列表按添加顺序当作一个大列表下载，多 P 视频自动展开分 P，支持 `-p` / `-iap`；接口私有，需要登录 Cookie（未登录时提示通过 `--cookie` 或配置文件提供 SESSDATA）。分享链接携带 `bvid` / `oid` 参数时只下载该单个视频（`bvid` 优先，本地解码）。
- 交互式逐集选择分 P：新增 `--interactive-pages` / `-iap`，下载前列出全部分 P 逐个确认是否下载（`[y]` 要，`[n]` 不要，`[a]` 剩余全部要，`[q]` 剩余全部不要，直接回车表示不要）；与 `--pages` 同时给出时以交互选择为准。
- Web 登录成功后自动校验凭据并打印账号名（best-effort，校验失败仅告警，不阻断登录）。
- Windows 7 兼容：`win-x64` 产物接入 YY-Thunks 与 VC-LTL（构建时 `-p:Win7Compatitable=true`），可在 Windows 7 上直接运行，无需安装 .NET 运行时；Windows 7 用户需先安装 [KB3140245](https://support.microsoft.com/help/3140245)（TLS 1.1 / 1.2 支持）。
- 纯图文动态导出：`opus` 子命令现支持非专栏的图文动态（`item.type == 0`），按其 `MODULE_TYPE_CONTENT` 正文导出 Markdown（此前会误判为专栏导致下载失败）。
- 顶部相册下载：专栏 / 图文动态的顶部相册（opus/detail 的 `MODULE_TYPE_TOP` 模块，前端样式 `.opus-module-top__album`）图片随正文一并下载，并置于 Markdown 文档最前。

### 变更

- 交互式选择清晰度更名：`--interactive` / `-ia` → `--interactive-quality` / `-iaq`。
- 手动分 P 选择更名：`--select-page` / `-p` → `--pages` / `-p`；serve 请求契约字段同步由 `selectPage` 改为 `pages`。
- 命令行选项按 README「参数说明」分组重排（解析模式 → 清晰度与编码 → 下载内容 → 直播录制 → 下载方式与性能 → 账号与凭据 → 文件、路径与调试），`--help` 显示顺序与文档一致。
- 扫码登录（Web / TV / APP）轮询接入全局取消与失败重试：`Ctrl+C` 可立即终止扫码等待，单次轮询失败自动重试至多 3 次，网络抖动不再直接中断登录。
- 旧版专栏（data.type == 0）HTML 降级转换策略调整：白名单标签（链接 / 加粗 / 斜体 / 代码 / 引用 / 标题 / 列表 / 分割线 / 段落换行）可靠转换为 Markdown，其余标签（img、span 样式、figure、table 等）原样保留——CommonMark 支持内嵌 HTML，保真优于剥壳；仅解码正文文本段，标签属性内的 HTML 实体（如 &quot;）保留原样；旧版转换产物标记 IsRawMarkdown，渲染时跳过行内转义。
- OpusImageUtil 抽出 NormalizeProtocol 统一协议补全（// 补 https、http 升 https），OpusHtmlToMarkdown 与 OpusMarkdownRenderer 复用，删除两处重复的 NormalizeUrl。
- 移除 `opus` 子命令：专栏 / 图文导出统一走根命令自动识别（`BBDown <专栏地址>`、`BBDown opus{id}`、`BBDown cv{id}`）；裸数字不再触发专栏，保留给视频 av 号简写。
- 列表型输入的「UP 主页」展示收紧：仅当列表内全部视频归属同一 UP 时才打印主页链接，混合多个 UP 的列表（稍后再看、收藏夹等）不再打印仅代表首个视频作者的误导性主页。

### 修复

- 修复交互式选择清晰度与 `--hide-streams` 的冲突消解失效：此前修正结果未贯穿到下载阶段，`-iaq -hs` 会不显示流列表却仍要求输入序号；现冲突在管道入口统一消解，手动选择时强制显示全部流。
- 修复 FLV 源交互式选择清晰度不生效：重解析后仍沿用首次解析的分段列表，实际下载的始终是默认清晰度；现按所选清晰度刷新分段列表。
- 修复 serve 任务可远程触发控制台输入阻塞：交互式选项（清晰度 / 逐集确认）依赖本地 stdin，现从 serve 请求契约移除，远程请求无法再让任务阻塞在 `Console.ReadLine`。
- 修复配音流序号越界崩溃：多角色配音流数少于主音频时，序号越界的角色不再抛异常，跳过该角色的配音并告警。
- 修复 article/view 版图片（para_type 3 的 line.pic）被误判为分割线、图片丢失的问题，现正确渲染为图片段落。
- 修复 link_card 无跳转地址（如 article/view 版角色卡只有 show_text）时输出 `> []( )` 空链接，改为输出带标题的引用文本。
- 修复旧版专栏 HTML 转换中 img / figure / 样式标签被剥壳消失的问题，现按原样保留。
- 修复纯图文动态 opus 下载失败：此前仅凭 `basic.rid_str` 判定专栏，动态的 rid_str 不是 cv 号，会请求正文接口返回 404；现按 `item.type` 区分专栏（1）与动态（0）。
- 修复图文动态正文解析失效：`MODULE_TYPE_CONTENT` 模块类型字段读取错误，导致动态正文被判为空。

## [v2.0.0-alpha.2]

### 新增

- 专栏 / 图文动态下载：新增独立 `opus` 子命令，支持图文导出；新增 `--no-images` 选项（导出专栏时不下载图片，Markdown 中保留远程图片链接）。
- UP 主空间投稿列表下载：URL 或 `space{mid}` 解析为空间投稿列表。
- 充电专属视频试看识别：命中试看片段时默认中止并提示，加 `--allow-preview` 可放行（输出文件名带 `[试看]` 前缀）。
- serve 新增 CORS 支持：仅当显式传入 `--cors-origin` 时才对该单一来源开放，默认关闭。
- 番剧详情页（`md{数字}`）解析为对应番剧，默认下载整季全部正片分集（`md2539` 或 `https://www.bilibili.com/bangumi/media/md2539`；内部编码为 `ep:ss{季_id}`，复用既有番剧整季链路）。
- 智能修复（AI 超分，qn=100）画质：番剧 / 课程 playurl 与番剧播放页请求改用含 8192 智能修复位的 fnval（12240）；WEB 端点按 PGC/UGC 分发（UGC 保持 4048，避免带该位返回 -400），TV 端点始终 4048。
- 智能修复权限提示：当 `support_formats` 声明该档但 dash 实际缺失对应轨道时，提示需登录大会员账号后重试。
- 评论区下载：新增 `--comment N`（默认 `0` 不下载，前 N 条）、`--comment-sort hot|time`（默认热度）、`--comment-formats json,txt`（默认两者都导出）、`--full-comment`（额外翻页抓全楼中楼）。走 `/x/v2/reply/wbi/main`（WBI 签名 + 游标分页），产物为 `<标题>.comments.json` / `<标题>.comments.txt`；按 `aid` 去重，与视频下载互不干扰，抓取失败降级为「拿到多少算多少」。`CommentFormat` 与弹幕格式解析逻辑各自独立。
- 直播录制：传入直播间地址（`live:` / `live.bilibili.com` / `m.live.bilibili.com`，房间短号自动换算）即可录制；新增 `--live-quality` / `-lq` 选项指定清晰度，默认原画（10000），可选 250 超清 / 400 蓝光 / 15000 2K / 20000 4K / 30000 杜比。录制为独立链路，不经 `WorkContext` 与音视频混流主干，拉取 `http_stream` + `flv` 流地址后分段落盘；录制中 `Ctrl+Break` 停录并合并为单个 mp4，`Ctrl+C` 中断则保留分段不合并。
- serve 单任务取消：新增 `POST /stop-task/{id}`，取消单个运行中 / 排队中的任务，不影响其余任务（全局 `Ctrl+C` 仍取消所有任务）。
- 内容组合选择：新增 `--get` / `-g`（默认 `avmsCiM`）、`--with` / `-w`、`--without` / `-W`，以字符集组合下载内容（get ∪ with − without），多个 `--get` / `--with` / `--without` 自动合并。字符含义：`a` 音频、`c` 独立封面、`C` 封面混流、`d` 弹幕、`i` 专栏图片、`m` 混流元数据、`M` 专栏 YAML Frontmatter、`o` 评论、`O` 全部评论、`S` AI 字幕、`s` 字幕、`v` 视频。
- API 通道单选：新增 `--api` / `-a`（默认 `web`，可选 `web` / `tv` / `app` / `intl`，忽略大小写），取代 `--tv-api` / `--app-api` / `--intl-api` 三个独立开关。
- 评论选项更名：`--comments-count` / `-cn`、`--comments-sort` / `-cs`、`--comments-formats` / `-cf`（原 `--comment` / `-cm`、`--comment-sort` / `-cms`、`--comment-formats` / `-cmf`）。
- 仅解析选项更名：`--info-only` / `-i`（原 `--show-info` / `-info`）。

### 变更

- 主项目按职责拆分命名空间与子文件夹（`Cli` / `Pipeline` / `Media` / `Mux` / `Serve` / `Download` / `Auth` / `Util`），并引入 `DownloadSession` / `DownloadTask` / `PageOutcome` / `AppEnv` 等贯穿全链路的契约类型。
- CLI 与 serve 共用统一的三段式下载主干；分 P 下载改用 `DownloadSession` 传参。
- Core 接口层拆分出 `PlayUrl` / `SignUtil` / `ViewPointUtil`（内部架构调整）。
- serve 进一步加固（SSRF 防护等）。
- 进度条采样逻辑重构，进度更新上移至 `DownloadTask`。
- 直播录制状态机具备断流退避重连、CDN failover、静默超时检测与磁盘满 / 连续失败保护；首段成功后锁定编码，避免失败轮换串编码导致合并时静默丢段。分段 FLV 合并为 mp4 时按编码分派 bitstream filter（avc → `h264_mp4toannexb`、hevc → `hevc_mp4toannexb`）。
- serve 启动参数收窄为 `ServeConfig` record；任务持有与进程级关停令牌 `Link` 的 `CancellationTokenSource`（`Cts` 标记 `[JsonIgnore]`，不进入任务 DTO 序列化）。
- 统一 DASH / FLV 混流收尾逻辑；`TrackSelect` 收口交互选轨与 FLV 流信息打印。
- 文案打磨、启用 HTTP/2、收藏夹多 P 并行拉取。
- `ss{数字}` 番剧季号默认下载整季（原仅下载首集），与 `md` 入口行为对齐；`ss` / `md` 均编码为 `ep:ss{季_id}`，无需新增内部 id 前缀。
- 轨道排序改用 `Config.QualityRank` 权重（取代原先隐式 qn 数值降序）：默认原生 1080P 优先于智能修复，未收录档位按 qn 数值插入位而非一律甩到末尾。
- 选轨与 playurl 查询等内部方法开放为 `internal` 以便单元测试覆盖。
- CI：Release 说明改为从 `CHANGELOG.md` 抽取对应版本小节（不再依赖自动生成 notes）。
- 内容选择选项整体移除：`--video-only` / `--audio-only` / `--danmaku-only` / `--cover-only` / `--sub-only` / `--danmaku` / `--no-sub` / `--no-cover` / `--no-metadata` / `--full-comment` / `--allow-ai` / `--no-images`，改用 `-g` / `-w` / `-W` 字符集表达（如 `-g a` 仅音频、`-W s` 不下载字幕、`-w S` 下载 AI 字幕、`-w d` 附带下载弹幕、`-g O` 全量评论）。
- 评论下载触发条件变更：需内容集含 `o` / `O` **且** `--comments-count > 0` 才真正抓取；`O` 替代 `--full-comment` 控制楼中楼深度。
- 专栏导出行为变更：内容集默认含 `M`，默认输出 YAML Frontmatter；图片下载由 `i` 控制（`-W i` 不下载图片、`-W M` 不输出 front matter）。
- 非法 `--api` 值在命令行报错退出；serve 请求体中的 `Api` / `Content` 使用字符串表达，非法值回落默认。

### 修复

- FLV 分支拒绝 HEVC / AV1 轨道。
- 修复交互选轨越界。
- 修复 `--cover-only` 与 FLV `isHevc` 判定问题。
- 修复番剧详情页 URL 正则误捕获 `md` 前缀，导致 `?media_id=md2539` 返回 `-400` 的解析失败。
- 番剧 / 季号接口查不到时不再因缺 `result` 抛出 `KeyNotFoundException`，改为带错误码的可读异常；`ss` 形态与非纯数字 id 不再静默回退课程接口，避免误命中 id 空间稠密、毫不相关的课程。
- 修复 `ep` / `ss` / `md` 番剧分集时长恒显示为 `00m00s`：此前构造分集时未读取接口返回的 `duration`；现按 PGC 的毫秒单位换算为秒后填入，分集列表与体积估算随之恢复正确。

## [v2.0.0-alpha.1]

### 新增

- 断点续传：基于显式分片清单 + SHA256 指纹（`PartFile`），新增 `--stop-on-error` 选项（遇错停止而非全程重试）。
- 凭据统一为单一 `BBDown.data` 文件（JSON 源生成器序列化，Cookie / refresh_token / TV / APP 凭据合并存储、互不覆盖）。
- 登录逻辑整合为统一的 `Login` 流程：Web / TV / APP 三态登录，扫码登录抽离为可测接口，落地 `refresh_token` 合并与主动续期。
- 新增 `InputResolver` 统一输入解析（av / BV / ep / ss / cheese / 收藏夹 / 合集 / 系列 / 空间等）。
- 重写配置文件解析为 `ConfigParser`，选项 `--config`（原 `--config-file`）。
- 新增选项：`--all`（下载全部分 P）、`--no-metadata`（不写元数据），以及短选项别名 `-a` / `-d` / `-s` / `-v`。
- 多 P 选择语法增强（`--select-page`）。
- 发布产物改为 AOT 单文件原生可执行（无需安装 .NET 运行时）。

### 变更

- 命令行解析迁移到 System.CommandLine。
- 大量 CLI 选项重命名 / 反转（升级时请注意）：
    - `--config-file` → `--config`
    - `--download-danmaku` → `--danmaku`（新增短选项 `-d`）；`--download-danmaku-formats` → `--danmaku-formats`
    - `--use-app-api` → `--app-api`；`--use-tv-api` → `--tv-api`；`--use-intl-api` → `--intl-api`；`--use-aria2c` → `--aria2c`；`--use-mp4box` → `--mp4box`
    - `--save-archives-to-file` → `--save-records`
    - `--language` → `--lang`
    - `--skip-cover` → `--no-cover`；`--skip-subtitle` → `--no-sub`
    - `--only-show-info` → `--show-info`
    - 选项反转：`--force-http` → `--no-force-http`；`--force-replace-host` → `--no-force-host`；`--multi-thread` → `--single-thread`；`--skip-ai` → `--allow-ai`
- WBI 签名与请求头对齐 bilibili-API-collect。
- 临时文件生命周期改为显式分片清单 + try/finally + 重试删除，避免音视频临时文件互相污染。
- Ctrl+C 优雅取消（`CancellationToken`）贯穿全链路（含外部子进程取消时杀进程）。
- aria2c / ffmpeg / mp4box 改用 `ArgumentList` 拼参。
- 字幕处理合并为候选表，语言映射改为数据表；番剧 → 课程回退改用语义化异常与候选链。
- 日志格式精简。
- 整库代码现代化、消除全部编译器警告、固化 `.editorconfig`、移除 ImplicitUsings 并补全显式 using、AOT 友好改造。

### 已弃用

- 删除兼容旧版本命令行参数的代码。

### 移除

- 彻底移除 Docker 支持（`Dockerfile` 删除）。
- 移除一批 CLI 选项：`--only-av1` / `--only-avc` / `--only-hevc`（编解码选择）、`--bandwith-ascending`、`--add-dfn-subfix`、`--aria2c-proxy`、`--no-padding-page-num`、`--show-all`、`--simply-mux`。
- 删除 `BBDownConfigParser` / `BBDownDownloadUtil` / `BBDownLoginUtil` / `BBDownMuxer` / `BBDownEnums` 等巨型 god-class（拆分为职责单一的模块）。
- 删除 `json-api-doc.md`。

### 修复

- 修复 Web 扫码登录取不到 Cookie / SESSDATA。
- 修复 gRPC 帧解析、收藏夹 id 拆分、bvid 转换等越界崩溃点。
- 重试合并为单层指数退避，异常不再静默吞掉。
- 未收录的 qn 不再抛 `KeyNotFoundException`。
- 修复 ASS 弹幕时间戳在分钟边界进位成 60 秒、颜色解析失败时产出畸形 ASS 标签。
- 修复混流失败此前永远检测不到、MergeFLV 绕过 `--ffmpeg-path`。
- 修复 serve 短任务导致接口 500（任务表改无锁并发容器）。
- 修复 dash 取流死循环。
- cheese：消除 ss 冗余请求、intl 自动回退、过滤锁定分集。
- 消除 JSON 子串嗅探，改用结构化判定。
- 修复 `--host` / `--ep-host` / `--tv-host` 默认值被覆盖为空的回归、以及配置文件完全失效。
- 补齐 `HttpResponseMessage` / `JsonDocument` 释放，消除跨文档悬垂 `JsonElement`。

### 安全

- 整体安全加固。
- serve 不再接受请求注入可执行路径、附加参数与工作目录；不再改写进程全局 `CurrentDirectory`，落盘路径全部绝对化。
- 可执行文件查找不再优先当前目录。
- aria2c / ffmpeg / mp4box 改用 `ArgumentList`，消除命令行参数注入。

[v2.0.0-alpha.1]: https://github.com/KaiHuaDou/BBDownNext/compare/259a5558cee0a349a7ebb60bd31e40c88e5bc1ed...v2.0.0-alpha.1
[v2.0.0-alpha.2]: https://github.com/KaiHuaDou/BBDownNext/compare/v2.0.0-alpha.1...v2.0.0-alpha.2
[v2.0.0-alpha.3]: https://github.com/KaiHuaDou/BBDownNext/compare/v2.0.0-alpha.2...v2.0.0-alpha.3
[v2.0.0-beta.1]: https://github.com/KaiHuaDou/BBDownNext/compare/v2.0.0-alpha.3...v2.0.0-beta.1
[v2.0.0-beta.2]: https://github.com/KaiHuaDou/BBDownNext/compare/v2.0.0-beta.1...v2.0.0-beta.2
[v2.0.0-rc.1]: https://github.com/KaiHuaDou/BBDownNext/compare/v2.0.0-beta.2...v2.0.0-rc.1
[v2.0.0-rc.2]: https://github.com/KaiHuaDou/BBDownNext/compare/v2.0.0-rc.1...v2.0.0-rc.2
[v2.0.0]: https://github.com/KaiHuaDou/BBDownNext/compare/v2.0.0-rc.2...v2.0.0
[v2.0.1]: https://github.com/KaiHuaDou/BBDownNext/compare/v2.0.0...v2.0.1
[v2.1.0]: https://github.com/KaiHuaDou/BBDownNext/compare/v2.0.1...v2.1.0
[v2.1.1]: https://github.com/KaiHuaDou/BBDownNext/compare/v2.1.0...v2.1.1
[v2.2.0]: https://github.com/KaiHuaDou/BBDownNext/compare/v2.1.1...v2.2.0
[v2.2.1]: https://github.com/KaiHuaDou/BBDownNext/compare/v2.2.0...v2.2.1
[v2.2.2]: https://github.com/KaiHuaDou/BBDownNext/compare/v2.2.1...v2.2.2
[v2.3.0]: https://github.com/KaiHuaDou/BBDownNext/compare/v2.2.2...v2.3.0
[v2.3.1]: https://github.com/KaiHuaDou/BBDownNext/compare/v2.3.0...v2.3.1
[v2.3.2]: https://github.com/KaiHuaDou/BBDownNext/compare/v2.3.1...v2.3.2
[v2.3.3]: https://github.com/KaiHuaDou/BBDownNext/compare/v2.3.2...v2.3.3
