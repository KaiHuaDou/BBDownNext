> [!CAUTION]
>
> #### 免责声明
>
> 本项目与哔哩哔哩及其关联公司（以下统称「平台方」）无隶属、授权、合作或背书关系，不提供平台方内容，主程序不含解密能力。
>
> 本项目仅供个人学习、研究和非商业性用途。请自行确认有权下载与使用目标内容，并遵守所在地法律法规与平台服务条款；开发者不承担因使用本工具引发的版权纠纷或法律责任，本项目按现状提供，无任何担保。权利人认为本项目侵犯权益的，可通过 [Issues](https://github.com/KaiHuaDou/BBDownNext/issues) 联系，本项目将立即处理。

<h1 align="center">BBDown vNEXT</h1>

<p align="center">
nilaoda/BBDown 的全面重构增强分支（上游已归档）。开源免费、跨平台的哔哩哔哩（B 站）视频下载 / 解析工具：命令行（CLI）与图形界面（BBDown.GUI，Avalonia 桌面端）两种客户端，支持视频 / 番剧 / 课程 / 直播 / 专栏 / 文集 / 空间图文 / 空间音频与动态 / 单音频（au 号）/ 稍后再看、8K / HDR / 杜比视界 / DASH / FLV、多线程与断点续传，并提供带鉴权令牌的 HTTP API 服务器。
</p>

<p align="center">
  <img alt=".NET" src="https://img.shields.io/badge/.NET-10.0-512BD4?logo=dotnet&logoColor=white" />
  <img alt="License" src="https://img.shields.io/badge/license-MIT-green.svg" />
  <a href="https://github.com/KaiHuaDou/BBDownNext/actions/workflows/ci.yml"><img alt="CI" src="https://github.com/KaiHuaDou/BBDownNext/actions/workflows/ci.yml/badge.svg" /></a>
  <a href="https://github.com/KaiHuaDou/BBDownNext/releases"><img alt="Release" src="https://img.shields.io/github/v/release/KaiHuaDou/BBDownNext?label=release" /></a>
  <img alt="Downloads" src="https://img.shields.io/github/downloads/KaiHuaDou/BBDownNext/total" />
  <a href="https://github.com/KaiHuaDou/BBDownNext/issues"><img alt="Issues" src="https://img.shields.io/github/issues/KaiHuaDou/BBDownNext" /></a>
  <a href="https://github.com/KaiHuaDou/BBDownNext/discussions"><img alt="Discussions" src="https://img.shields.io/badge/Discussions-%E5%BC%80%E5%90%AF-1EAEDB" /></a>
</p>

<p align="center">
  <a href="#特性">特性</a> ·
  <a href="#与原版-bbdown-的差异">与原版差异</a> ·
  <a href="#安装">安装</a> ·
  <a href="#快速开始">快速开始</a> ·
  <a href="#参数说明">参数说明</a> ·
  <a href="#子命令">子命令</a> ·
  <a href="#图形界面">GUI</a> ·
  <a href="#服务器模式">服务器模式</a> ·
  <a href="#数据文件格式">数据文件格式</a> ·
  <a href="./docs/PROTOCOL.md">后处理协议</a> ·
  <a href="#常见问题">常见问题</a> ·
  <a href="./TODO.md">路线图</a> ·
  <a href="./SECURITY.md">安全</a> ·
  <a href="./CONTRIBUTING.md">贡献</a>
</p>

> 问题反馈与功能建议请前往 [Issues](https://github.com/KaiHuaDou/BBDownNext/issues)；使用交流请前往 [Discussions](https://github.com/KaiHuaDou/BBDownNext/discussions)。

---

## 为什么选择 BBDown vNEXT

- **下载可靠**：多线程分片与断点续传、分片级重试、续传元数据自愈校验、下载请求头统一注入。
- **serve 开箱即用**：`/api/v1/tasks` REST 接口、任务队列与并发控制、始终开启的 WebSocket 事件流；安全侧含 SSRF 防护、CORS 默认仅回环放行、凭据门、令牌鉴权、限流与错误脱敏，详见 [服务器模式](#服务器模式)。
- **三种客户端共享同一核心**：CLI、GUI、serve 使用同一下载链路与同一套配置，交互请求（逐集确认 / 选清晰度 / 选轨）由各宿主应答。
- **工程规范**：下载能力集中 `BBDown.Core`、依赖单向无环、`ResourceId` 联合类型缺分支编译报错、单文件 / 单方法行数上限、Microsoft Testing Platform 测试栈。
- **拿来即用**：AOT 单文件发布，免安装 .NET 运行时；另有 Windows 7 兼容产物与 musl 静态产物。
- **CLI 干净直接**：顶层子命令只有 `login` / `serve`，其余输入（视频 / 番剧 / 课程 / 直播 / 专栏 / 文集 / 空间 / 稍后再看等）由根命令自动识别，裸编号与 b23.tv 短链可直接输入；下载内容由 `-g` / `-w` / `-W` 字符集表达；退出码 0 / 1 / 2 / 130。
- **可扩展**：外部后处理协议与插件生态
- **测试覆盖**：解析、混流、serve 安全等核心路径有单元测试守护。

## 特性

- 内容与来源
    - **视频 / 番剧 / 课程** · 直播回放、收藏夹、合集 / 系列、UP 主空间列表、稍后再看列表
    - **内容组合选择** · `-g` / `-w` / `-W` 自由组合音频、视频、字幕、弹幕、封面、评论等（get ∪ with − without）
    - **多 P 批量选择** · `-p` 支持单集、列表、区间、`latest`；`-iap` 逐集交互确认
    - **专栏 / 图文导出** · 专栏、文集、空间图文投稿与空间动态页导出为 Markdown，图片可选本地下载；内容含 `o` / `O` 时同时导出评论区（`O` 抓全楼中楼）；空间动态页同时下载其中的视频与转发内容（该接口当前不可用，见 [#2](https://github.com/KaiHuaDou/BBDownNext/issues/2)）
    - **空间音频 / 单音频** · 空间音频投稿逐条下载音频与歌词 `.lrc`，付费曲目未登录时下载试听片段并提示；`au{数字}` 下载单条音频
- 解析
    - **4 种 API 通道** · `--api` 单选 `web` / `tv` / `app` / `intl`；兼容 BiliPlus 代理，WEB 通道自动 WBI 签名
    - **解析优先** · `--info-only` 查看可用流；`-iaq` / `-iap` 交互式选择清晰度与分 P（展示分辨率 / 编码 / 帧率 / 码率 / 估算体积）
- 媒体与封装
    - **DASH / FLV** · 杜比视界、HDR、8K、高码率音视频流
    - **4 种混流方式** · `--mux` 支持 `none` / `mpeg4`（默认）/ `mp4box` / `mkv`
    - **编码与画质优先级** `-e` / `-q`；弹幕（XML / ASS）、字幕、封面、AI 字幕按需下载
    - **混流增强** · 写入元数据与章节，多 P 写入分 P 序号与总集数，`mp4box` 编入配音 / 背景音轨
    - **封面嵌入** · `C` 嵌入视频（attached\_pic），`c` 单独保存封面文件
    - **外部后处理** · `--post-process` 调起外部进程处理轨道文件 → [PROTOCOL.md](./docs/PROTOCOL.md)
- 直播录制
    - **直播间直录** · `live12345` 或直播间地址直接录制，短号自动换算真实房间号
    - **清晰度可选** · `--live-quality`（默认原画），支持原画 / 蓝光 / 超清 / 高清 / 流畅 / 2K / 4K / 杜比
    - **可控停录** · `Ctrl+Break` 停录并合并分段，`Ctrl+C` 中断保留分段不合并
- 下载与可靠性
    - **断点续传** · 续传元数据随临时文件保存；恢复时比对服务端大小，内容已变化则重新下载
    - **分级重试** · 分片瞬态故障自动退避重试；每个下载项独立重试（默认额外 3 次），非必要项耗尽仅跳过，音视频与混流耗尽只影响该分 P
    - **并发与节流** · `--single-thread` 限制并发；`--delay-per-page` 控制分 P 间隔；`--max-retry` 控制重试次数
    - **归档跳过** · `--save-records` 记录已下载分 P 并自动跳过
    - **进度显示** · 进度条仅在实际下载音视频轨时显示，与日志、交互输入互不污染
- 账号与配置
    - **扫码登录**（WEB / TV / APP），凭据自动保存并支持 `refresh_token` 续期
    - **自定义文件名 / 日期** `-F` / `-M`；配置文件 `BBDown.config`
    - **CDN / PCDN 控制** · `--upos-host` 自定义 CDN 服务器，`--allow-pcdn` 按需放行 PCDN 域名
    - **日志脱敏** · Cookie、access\_token 与密钥不落明文日志
    - **请求凭据门** · 携带 Cookie 的请求仅发往 B 站官方域或显式配置的 host（`--host` / `--ep-host` / `--tv-host`）
- 客户端
    - **CLI** · 跨平台（Win / Linux / macOS），AOT 单文件发布
    - **GUI** · 单窗口 Avalonia：任务队列与并发控制、WEB / TV / APP 三通道各自独立扫码登录与登录态展示、拖放输入、队列持久化、窗口尺寸记忆、选项随程序便携保存；交互选项在窗口内弹窗应答；发布 Windows / macOS / Linux 三平台（Windows x64 另有 Win7 兼容包）
    - **serve** · HTTP JSON API 与 WebSocket 事件流（[API.md](./docs/API.md)）：任务队列、并发控制、令牌鉴权、限流与错误脱敏；凭据由 CLI / GUI 的 `login` 命令写入本机 `BBDown.data`，任务请求不携带凭据字段
    - **WebUI 前端** · `BBDown.WebUI`（WIP，尚未生产可用）
- 插件与产物
    - **示例插件** · `Plugins/BBDown.Sample` 提供协议最小实现模板
    - **Windows 7 兼容** · `win7-x64` 产物可直接在 Windows 7 运行（无需安装 .NET 运行时）
    - **musl 静态产物** · `linux-musl-x64` / `linux-musl-arm64`，无动态依赖，可直接放入容器运行
- 工程品质
    - **消息 / 进度 / 交互总线** · `MessageBus` / `ProgressBus` / `AskBus` 三总线：Core 侧只有值对象消息与交互请求，CLI / GUI / serve 宿主订阅展示与应答；进度按阶段划分，高频快照不进事件队列、低频事件不丢失
    - **1200+ 单元测试**，覆盖解析、混流、serve 安全等全部核心路径
    - **分层清晰** · 下载能力集中在 `BBDown.Core`（`Pipeline` / `Media` / `Mux` / `Download` / `Live` / `Auth` / `Fetcher` / `PlayUrl` / `Opus` / `Comment` / `Entity` / `Util`），CLI 与 serve 留在 `BBDown`（`Cli` / `Serve`）；依赖单向成树（`check-deps` 守护）
    - **代码规模约束** · 单文件 ≤ 384 行、单方法 ≤ 128 行（`just tokei` 守护），超出即拆分
    - **类型安全** · `ResourceId` 联合类型（17 个子类型：Av / Ep / Season / CheeseEp / CheeseSeason / Fav / MediaList / Series / Space / WatchLater / LiveRoom / OpusArticle / ReadList / SpaceOpus / SpaceAudio / SpaceDynamic / Audio），按类型分发、缺分支编译报错
    - **现代测试栈** · 测试运行器为 Microsoft Testing Platform（xunit.v3 4.0.0），自带代码覆盖率与 Trx 报告
    - **现代 .NET** · C# 15、全部语法兼容 AOT、不可变 record、纯函数优先；清晰度档位与内容字符表由 Core 枚举生成

## 与原版 BBDown 的差异

本仓库是 [nilaoda/BBDown](https://github.com/nilaoda/BBDown) 的增强分支。与原版相比：

| 维度         | 原版 nilaoda/BBDown                                | 本分支                                                                                                                                |
| ------------ | -------------------------------------------------- | ------------------------------------------------------------------------------------------------------------------------------------- |
| 登录与凭据   | `login` / `logintv` 分离，APP 需抓包，凭据分离文件 | 统一 `login`（`--tv` / `--app` 扫码），`refresh_token` RSA-OAEP 主动续期，单一 `BBDown.data`                                          |
| 解析与风控   | 无 WBI 签名                                        | WBI 签名（playurl / view / 字幕 / 空间列表）、`--api` 四通道单选、BiliPlus 代理、intl 模式                                            |
| CLI 设计     | 散点子命令 + 多布尔开关                            | 子命令精简为 `login` / `serve`，根命令自动识别输入；`-g` / `-w` / `-W` 字符集表达内容；退出码 0 / 1 / 2 / 130                         |
| 下载引擎     | 自研分片下载器 + 清单文件，基础续传                | Downloader 库：分片级重试、自愈式断点续传、下载头统一注入                                                                             |
| 内容能力     | 基础                                               | 直播录制、专栏 / 图文导出、空间投稿、稍后再看、充电试看识别（退出码 2）、封面嵌入 `C`、mkv 混流                                       |
| serve        | `/add-task` 散点端点 + 基础令牌                    | `/api/v1/tasks` 规范 REST（202 受理 / 200 重复 / 400 非法 / 429 限流）+ WebSocket 事件流 + SSRF / CORS / 凭据门 / 限流 / 脱敏全套安全 |
| 客户端与发布 | 仅 CLI，无 AOT 产物                                | CLI + GUI（Avalonia）+ serve + WebUI + 插件生态；AOT 单文件、Win7 兼容、musl 静态产物                                                 |
| 工程与测试   | VSTest，测试较少                                   | 1200+ 单元测试（Microsoft Testing Platform）、依赖单向无环、单文件 / 单方法行数约束、日志脱敏                                         |

逐项对照与源码位置见 [docs/compared-to-upstream.md](./docs/compared-to-upstream.md)。

## 安装

前往 [Releases](https://github.com/KaiHuaDou/BBDownNext/releases) 页面，下载最新发布版本。

前往 [Actions](https://github.com/KaiHuaDou/BBDownNext/actions) 页面，下载构建版本。

Windows 7 用户请下载 `BBDown-win7-x64` 产物，并安装 [KB3140245](https://support.microsoft.com/help/3140245)（TLS 1.1 / 1.2 支持）后再使用。

## Docker

仓库根目录提供 `Dockerfile`（基于 `linux-musl-x64` 静态产物，运行时镜像自带 FFmpeg）。

```bash
docker build -t bbdown .
docker run --rm -v "$PWD:/downloads" bbdown --work-dir /downloads "https://www.bilibili.com/video/BV16h4y137YS"
```

产物为静态 musl 二进制，也可不写 Dockerfile、直接把 Release 中的 `linux-musl-x64` 产物 `COPY` 进 `scratch` / `distroless` 镜像运行（需自带 FFmpeg 用于混流，或 `--mux none` 跳过混流）。

## 构建

需要先安装 [.NET SDK](https://dot.net)（版本 ≥ 10.0，具体版本以仓库 `global.json` 为准）。

```bash
git clone https://github.com/KaiHuaDou/BBDownNext.git --depth 1
cd BBDown
dotnet build -c Release
```

构建产物位于各项目的 `bin/Release/net11.0/` 目录下

### AOT 单文件

```bash
dotnet publish BBDown -r <RID> -c Release -o <DEST>
```

构建产物位于 `<DEST>` 中

### Windows 7 兼容

```bash
dotnet publish BBDown -r win-x64 -c Release -o <DEST> -p:Win7Compatitable=true
```

特定平台细节可参考 [ci.yml](https://github.com/KaiHuaDou/BBDownNext/blob/master/.github/workflows/ci.yml)

### 图形界面

BBDown.GUI 是图形界面（GUI）客户端（Avalonia），目标框架 `net11.0-windows`：

```bash
dotnet build BBDown.GUI -c Release
```

产物位于 `BBDown.GUI/bin/Release/net11.0-windows/` 下，独立运行，直接复用 `BBDown.Core` 下载库，无需额外的 `BBDown.exe`。

图形界面由独立 CI（[gui.yml](https://github.com/KaiHuaDou/BBDownNext/blob/master/.github/workflows/gui.yml)）在 Windows / macOS / Linux（各 `x64` / `arm64`，Linux 仅 glibc）构建自包含 AOT 单文件产物并上传，可手动触发追加到最新 Release；Windows `x64` 另产出 Win7 兼容包（`Win7Compatitable=true`，YY-Thunks / VC-LTL 静态消除 CRT 依赖），`win-arm64` 不构建 Win7 兼容版。

### Web 前端

BBDown.WebUI 是 serve 模式的 Web 前端（Vue 3 + Vite + TypeScript，pnpm workspace）：任务提交、进度列表、下载日志与选项交互，经 serve 的 REST 任务控制与始终开启的 WebSocket 事件流通信（任务列表与完成态由 `taskList` 帧推送驱动，无轮询）：

```bash
cd BBDown.WebUI
pnpm install
pnpm dev        # 开发服务器
pnpm build      # 生产构建
pnpm test:unit  # Vitest 单元测试
pnpm lint       # oxlint 静态检查
pnpm fmt        # oxfmt 格式化
```

## 依赖

- **FFmpeg**：用于音视频下载与混流（推荐）。BBDown 会在 `PATH` 与程序所在目录中自动查找；也可用 `--ffmpeg-path` 显式指定。
- **MP4Box**：可选，用于杜比视界等特殊封装的混流。可用 `--mux mp4box` 切换为 MP4Box 混流，或用 `--mp4box-path` 指定路径。
- **aria2c**：可选，用于多线程加速下载。可用 `--aria2c` 启用，或用 `--aria2c-path` 指定路径。

> 放在 BBDown 同目录或系统 `PATH` 中即可被自动识别。专栏导出不经过混流，无需 FFmpeg。
>
> **容器部署**：`linux-musl-x64` / `linux-musl-arm64` 产物为静态链接，无动态依赖，可直接 `COPY` 进 `scratch` / `distroless` 等镜像运行；仓库另提供现成 `Dockerfile`（见上文「Docker」节）。需要混流时在镜像中自带 FFmpeg（或使用 `--mux none` 跳过混流）。

## 快速开始

以下为命令行（CLI）用法；Windows 用户也可直接使用图形界面 BBDown.GUI，覆盖视频 / 番剧 / 直播录制 / 专栏 / 文集 / 空间投稿 / 单音频等目标，无需命令行操作。

```bash
# 下载一个视频（默认下载最高清晰度）
BBDown "https://www.bilibili.com/video/BV16h4y137YS"

# 仅解析，不下载，查看可用流
BBDown "BV16h4y137YS" -i

# 仅下载音频
BBDown "BV16h4y137YS" -W v

# 指定清晰度与编码优先级
BBDown "BV16h4y137YS" -q "1080P 高码率" -e "avc,flac"

# 下载并另存独立封面（-w c），自动内嵌封面
BBDown "BV16h4y137YS" -w c

# 下载番剧 / 课程
BBDown "ep68540" --api tv

# 只看下一个 UP 的投稿列表，不下载
BBDown "space402787936" --info-only

# 下载一篇专栏并导出为 Markdown
BBDown cv51908655
BBDown opus1230485246732926996

# 导出一个文集内的全部专栏
BBDown "https://www.bilibili.com/read/readlist/rl75249"

# 导出一个 UP 主的全部图文 / 专栏投稿
BBDown "https://space.bilibili.com/213741/upload/opus"

# 下载一个 UP 主的全部音频投稿（音频 + 歌词 .lrc）
BBDown "https://space.bilibili.com/213741/upload/audio"

# 下载一条单音频（音频 + 歌词 .lrc）
BBDown "au12345"

# 录制一个直播间（默认原画清晰度，短号自动换算）
BBDown "https://live.bilibili.com/12345"

# 指定直播清晰度（250 超清 / 400 蓝光 / 10000 原画）
BBDown "live12345" -lq 400
```

### 支持的输入

- **视频页 URL**：`https://www.bilibili.com/video/BV...`（可用 `?p=` 指定分 P）
- **短链**：`b23.tv/...`
- **裸编号**：`av{数字}`、`BV{字符}`、`ep{数字}`、`ss{数字}`、纯数字按 `ep` 解析（如 `402787936`）、`space{mid}`
- **番剧 / 影视 / 课程**：`/bangumi/play/...`、`/cheese/...`、番剧 `md{数字}` 详情页（如 `https://www.bilibili.com/bangumi/media/md2539`，或简写 `md2539`）、`/bangumi/play/ss{季_id}`（或简写 `ss{数字}`）。`md` 与 `ss` 两种入口**均默认下载整季全部正片分集**（不含 OP/ED/PV 等 `section` 内容，可用 `-p` 指定具体集）；`ep{数字}` 则只下载该单集。
- **合集 / 系列**：UP 主空间的 `lists/` 页面（`business=space_collection` 为合集，`business=space_series` 为系列）
- **收藏夹**：UP 主空间的 `favlist` 页面
- **稍后再看**：`https://www.bilibili.com/watchlater/`、`https://www.bilibili.com/watchlater/#/list`、`https://www.bilibili.com/list/watchlater`、`https://www.bilibili.com/?page=WatchLater`（整个列表按添加顺序作为大列表下载，多 P 自动按集拆分，支持 `-p` / `-iap`；接口私有，需登录 Cookie）。分享链接带 `bvid` / `oid` 参数时只下载该单个视频。
- **空间投稿列表**：UP 主空间首页 / `upload/video` / `video?tid=0`，也可直接传 UP mid（`402787936`）或 `space402787936`。默认按**最新发布**（`pubdate`）倒序拉取**全部**投稿；课堂视频、无法解析的稿件（直播回放 / 充电专属 / 已删除等）会**跳过并告警**，不中断整批。
- **专栏 / 图文**：`https://www.bilibili.com/opus/{opus_id}`、`https://www.bilibili.com/mobile/opus/{opus_id}`、`https://www.bilibili.com/read/cv{cv_id}`、`https://www.bilibili.com/read/mobile/{cv_id}`，以及前缀写法 `opus:{opus_id}` / `opus{opus_id}` / `cv{cv_id}`。专栏导出为 Markdown 文件，详见 [专栏 / 图文导出](#专栏--图文导出)。
- **文集**（专栏合集）：`https://www.bilibili.com/read/readlist/rl{rl_id}`，或简写 `rl{rl_id}` / `readlist{rl_id}`。逐篇导出为 Markdown，落在 `工作目录/文集名/` 下；单篇失败跳过并告警，全部结束时汇总抛出。
- **空间图文 / 空间动态**：`https://space.bilibili.com/{mid}/upload/opus` 或简写 `spaceOpus{mid}`，仅提取图文动态（`MAJOR_TYPE_OPUS`）导出 Markdown。`https://space.bilibili.com/{mid}/dynamic` 或简写 `spaceDynamic{mid}` 为空间动态页，按动态类型分发下载：图文动态导出 Markdown、视频动态（`MAJOR_TYPE_ARCHIVE`）复用视频管道下载（`-g` / `-W` 等选项全部适用）、转发动态取原动态按其类型处理；直播 / 剧集更新等其余类型跳过。产物落在 `工作目录/UP 名/` 下。接口需 WBI 签名与 buvid3，未登录可能被风控拦截（提示登录后重试）。该接口当前不稳定：获取动态列表阶段基本必然返回 `412 (Precondition Failed)`，空间动态暂不可用（[#2](https://github.com/KaiHuaDou/BBDownNext/issues/2)）。
- **空间音频投稿 / 单音频**：`https://space.bilibili.com/{mid}/upload/audio`（旧版 `/audio` 页同义），或简写 `spaceAudio{mid}`，逐条下载音频文件（m4a 等，web 端恒 192K）与歌词 `.lrc`，落在 `工作目录/UP 名/` 下；付费 / 大会员曲目未登录时为试听片段（下载时提示）。单条音频可输入 `https://www.bilibili.com/audio/au{au_id}` 或简写 `au{au_id}`。
- **直播间**（独立录制链路）：`https://live.bilibili.com/{房间号}`、`https://m.live.bilibili.com/{房间号}`、`live{房间号}`（直写形式，不写冒号，如 `live12345`；房间号短号自动换算为真实 ID）。裸数字按 `ep` 解析、不进入直播链路；直播链路不依赖 `WorkContext`，直接拉取 `http_stream` + `flv` 流地址录制。

> 命令行、配置文件与 `serve` 接口使用同一套写法。

## 参数说明

### 解析模式

| 参数        | 简写   | 说明                                                                                        |
| ----------- | ------ | ------------------------------------------------------------------------------------------- |
| `--api`     | `-a`   | 指定 API 解析通道：`web` / `tv` / `app` / `intl`，默认 `web`，忽略大小写（详见脚注 [^api]） |
| `--host`    | <br /> | 指定 BiliPlus host（详见脚注 [^host]）                                                      |
| `--ep-host` | <br /> | 指定 BiliPlus EP host（详见脚注 [^ep-host]）                                                |
| `--tv-host` | <br /> | 自定义 TV 端接口请求 Host（用于代理 `api.snm0516.aisee.tv`）                                |
| `--area`    | <br /> | 使用 BiliPlus 时指定区域：`hk` / `tw` / `th`                                                |

> `--api` 单值选择解析通道；`web` 之外的模式按需携带对应凭据（`--access-token` 等）。番剧 / 课程在 `tv` 或 `intl` 下不可用时自动回退 `web`。

### 清晰度与编码

| 参数                    | 简写   | 说明                                                     |
| ----------------------- | ------ | -------------------------------------------------------- |
| `--encoding-priority`   | `-e`   | 视频及音频编码选择优先级（详见脚注 [^encodingpriority]） |
| `--dfn-priority`        | `-q`   | 画质优先级（详见脚注 [^dfnpriority]）                    |
| `--audio-quality`       | `-aq`  | 音频档位优先级（详见脚注 [^audioquality]）               |
| `--video-ascending`     | `-va`  | 视频升序（最小体积优先）                                 |
| `--audio-ascending`     | `-aa`  | 音频升序（最小体积优先）                                 |
| `--interactive-quality` | `-iaq` | 交互式选择清晰度                                         |
| `--hide-streams`        | `-hs`  | 不显示所有可用音视频流                                   |
| `--info-only`           | `-i`   | 仅解析，不下载                                           |
| `--all`                 | <br /> | 展示所有分 P 标题                                        |

> 同时指定 `-e` 与 `-q` 时，以命令行书写的先后为准（写在前的优先）。`-q` 仅作用于清晰度筛选，编码仍由 `-e` 控制。
> **封装对** **`-q`** **的影响：**
>
> - **DASH**：先按 `-q` 请求一次，再额外以最高清晰度请求一次以取得「免二压 / 原始画质」视频轨（两次结果取并集）。因此 DASH 比 FLV 多一次播放地址请求。
> - **FLV**：固定以最高清晰度请求播放地址，用户通过 `-q` 指定的清晰度优先级对它**不生效**——FLV 只会产出单一最高清视频流（仍可按 `-e` 选编码）。

### 下载内容

| 参数                 | 简写   | 说明                                                       |
| -------------------- | ------ | ---------------------------------------------------------- |
| `--get`              | `-g`   | 设置下载内容字符集，默认 `avmsSCiAM`（详见脚注 [^get]）    |
| `--with`             | `-w`   | 在 `--get` 基础上追加内容字符                              |
| `--without`          | `-W`   | 在 `--get` 与 `--with` 基础上移除内容字符                  |
| `--danmaku-formats`  | `-ddf` | 指定需下载的弹幕格式（详见脚注 [^danmakuformats]）         |
| `--comments-count`   | `-cn`  | 下载评论区前 N 条评论（默认 `0`，即不下载）                |
| `--comments-sort`    | `-cs`  | 评论排序：`hot`（热度，默认）或 `time`（最新）             |
| `--comments-formats` | `-cf`  | 指定评论导出格式（详见脚注 [^commentformats]）             |
| `--mux`              | `-m`   | 混流方式：`none` / `mpeg4`（默认）/ `mp4box` / `mkv`       |
| `--post-process`     | <br /> | 指定外部后处理进程（详见脚注 [^postprocess]）              |
| `--allow-preview`    | `-P`   | 允许下载充电专属视频的试看片段（详见脚注 [^allowpreview]） |
| `--lang`             | <br /> | 设置混流音频语言代码，如 `chi`、`jpn` 等                   |

多个字符连写（如 `-g av`、`-W sS`），也可重复选项（如 `-W s -W S`）；一个值里允许带空格或逗号。

内容字符对照表：

| 字符 | 含义         | 字符 | 含义                         |
| ---- | ------------ | ---- | ---------------------------- |
| `a`  | 音频         | `o`  | 评论                         |
| `v`  | 视频         | `O`  | 全部评论（含楼中楼全部回复） |
| `c`  | 独立封面文件 | `C`  | 封面嵌入                     |
| `d`  | 弹幕         | `m`  | 嵌入元数据（标题 / 描述等）  |
| `D`  | 全部弹幕     | `A`  | 专栏 Markdown 文件           |
| `s`  | 字幕         | `i`  | 专栏图片                     |
| `S`  | AI 字幕      | `M`  | 专栏 YAML Frontmatter        |

只有 `a` / `v` 或 `--info-only` 需要解析播放地址；`c` / `d` / `D` / `s` / `S` 各自请求自己的接口，`o` / `O` 由评论区接口产出。取不到播放地址（大会员、付费、区域限制等）不影响这些字符对应的产物。`d` 走采样 XML 接口，只含热门弹幕；`D` 按 360 秒一段请求播放器分段接口再合并，弹幕数远多于 `d`，代价是每段一次请求。

#### 旧选项参考表

| 旧选项                  | 新写法                                     |
| ----------------------- | ------------------------------------------ |
| `--audio-only` / `-a`   | `-W v`（默认集去掉视频）                   |
| `--video-only` / `-v`   | `-W a`（默认集去掉音频）                   |
| `--danmaku-only` / `-d` | `-g d`（默认集不含弹幕，重设为仅弹幕）     |
| `--cover-only` / `-c`   | `-g c`（默认集不含独立封面，重设为仅封面） |
| `--sub-only` / `-s`     | `-g s`                                     |
| `--danmaku` / `-dd`     | `-w d`（默认集上附加弹幕）                 |
| `--no-sub`              | `-W s`                                     |
| `--no-cover`            | `-W C`（默认集不含独立封面，去掉封面混流） |
| `--no-metadata`         | `-W m`                                     |

### 直播录制

| 参数             | 简写  | 说明                                                                                                                                          |
| ---------------- | ----- | --------------------------------------------------------------------------------------------------------------------------------------------- |
| `--live-quality` | `-lq` | 直播录制清晰度：30000 杜比 / 20000 4K / 15000 2K / 10000 原画（默认）/ 400 蓝光 / 250 超清 / 150 高清 / 80 流畅；未登录时服务端通常只给到 250 |

- 录制中 `Ctrl+Break` 可停录并把分段合并为单个 `mp4`
- `Ctrl+C` 则中断录制、保留已写入分段（不合并）
- 同一进程可并发录制多个直播间，`Ctrl+Break` 只停对应录制、互不影响。

### 专栏 / 图文导出

- 纯图文动态（非专栏的文章类 opus）也按正文导出为 Markdown
- Markdown 文件由内容字符 `A` 控制是否生成（默认导出）：`-W A` 只下载图片与评论；`M` 只控制 YAML Frontmatter 是否嵌入
- 默认会把正文中的图片下载到本地 `<标题>/images/` 子目录，并在 Markdown 中用相对路径引用
- 专栏 / 图文动态的顶部相册图片随正文一并下载，并置于文档最前。
- 内容包含 `o` / `O` 时同时导出评论区（前 `--comments-count` 条；`O` 抓全楼中楼），产物为 Markdown 同名的 `.comments.json` / `.comments.txt`；文集与空间图文批量导出时逐篇生效，批量配合 `O` 的请求量较大，建议控制 `--comments-count`。

### 下载方式与性能

| 参数               | 简写     | 说明                                                                                   |
| ------------------ | -------- | -------------------------------------------------------------------------------------- |
| `--aria2c`         | `-aria2` | 调用 aria2c 下载（需自行准备二进制）                                                   |
| `--aria2c-args`    | <br />   | 调用 aria2c 的附加参数（详见脚注 [^aria2cargs]）                                       |
| `--single-thread`  | `-st`    | 使用单线程下载，用于不支持 Range 的服务器；不加此选项即默认多线程                      |
| `--delay-per-page` | <br />   | 分 P 之间下载的间隔时间，单位秒，默认 `0`（无间隔）                                    |
| `--max-retry`      | <br />   | 每个下载项（字幕 / 封面 / 弹幕 / 音视频 / 混流等）在首次尝试外的额外重试次数，默认 `3` |
| `--upos-host`      | <br />   | 自定义 upos（CDN）服务器                                                               |
| `--no-force-host`  | <br />   | 不强制替换下载服务器 host（默认强制替换，加此选项才不替换）                            |
| `--allow-pcdn`     | <br />   | 不替换 PCDN 域名，仅在正常情况与 `--upos-host` 均无法下载时使用                        |
| `--no-force-http`  | <br />   | 下载音视频默认以 HTTP 替换 HTTPS；加此选项则不降级（保持 HTTPS）                       |

### 账号与凭据

| 参数             | 简写     | 说明                                            |
| ---------------- | -------- | ----------------------------------------------- |
| `--cookie`       | <br />   | 字符串 cookie，用于下载网页接口的会员内容       |
| `--access-token` | `-token` | access\_token，用于下载 TV / APP 接口的会员内容 |
| `--user-agent`   | `-ua`    | 指定 user-agent；不指定则使用随机 user-agent    |

### 文件、路径与调试

| 参数                   | 简写   | 说明                                                                                |
| ---------------------- | ------ | ----------------------------------------------------------------------------------- |
| `--file-pattern`       | `-F`   | 自定义单 P 存储文件名（支持内置变量，见下）                                         |
| `--multi-file-pattern` | `-M`   | 自定义多 P 存储文件名（支持内置变量，见下）                                         |
| `--pages`              | `-p`   | 选择分 P（语法详见脚注 [^selectpage]）                                              |
| `--interactive-pages`  | `-iap` | 逐集确认是否下载：\[y] 要，\[n] 不要，\[a] 剩余全部要，\[q] 剩余全部不要，回车=不要 |
| `--work-dir`           | <br /> | 设置下载输出目录（仅重定向下载产物，配置/记录/凭据仍存于程序目录）                  |
| `--ffmpeg-path`        | <br /> | 指定 FFmpeg 路径                                                                    |
| `--mp4box-path`        | <br /> | 指定 MP4Box 路径                                                                    |
| `--aria2c-path`        | <br /> | 指定 aria2c 路径                                                                    |
| `--save-records`       | <br /> | 将下载过的视频记录到本地文件，用于后续跳过同一视频                                  |
| `--stop-on-error`      | <br /> | 遇到分 P 下载失败时立即停止（详见脚注 [^stoponerror]）                              |
| `--config`             | <br /> | 读取指定的 BBDown 本地配置文件（默认为程序目录下的 `BBDown.config`）                |
| `--debug`              | `-D`   | 输出调试日志                                                                        |

#### 文件名内置变量

单 P 默认文件名：`<videoTitle>`；多 P 默认文件名：`<videoTitle>/[P<pageNumberWithZero>]<pageTitle>`。
可用变量：

| 变量                   | 含义                                             |
| ---------------------- | ------------------------------------------------ |
| `<videoTitle>`         | 视频主标题                                       |
| `<pageNumber>`         | 分 P 序号                                        |
| `<pageNumberWithZero>` | 分 P 序号（前缀补零）                            |
| `<pageTitle>`          | 分 P 标题                                        |
| `<bvid>`               | 视频 BV 号                                       |
| `<aid>`                | 视频 aid                                         |
| `<cid>`                | 视频 cid                                         |
| `<dfn>`                | 视频清晰度                                       |
| `<res>`                | 视频分辨率                                       |
| `<fps>`                | 视频帧率                                         |
| `<videoCodecs>`        | 视频编码                                         |
| `<videoBandwidth>`     | 视频码率                                         |
| `<audioCodecs>`        | 音频编码                                         |
| `<audioBandwidth>`     | 音频码率                                         |
| `<ownerName>`          | 上传者名称                                       |
| `<ownerMid>`           | 上传者 mid                                       |
| `<publishDate>`        | 收藏夹 / 番剧 / 合集发布时间                     |
| `<videoDate>`          | 视频发布时间（分 P 视频与 `<publishDate>` 相同） |
| `<apiType>`            | API 类型（TV / APP / INTL / WEB）                |

> **自定义日期格式**：`<publishDate>` / `<videoDate>` 后可接 `:` + .NET 的 `DateTime` 格式串，例如 `<publishDate:yyyyMMdd>`、`<videoDate:yyyy-MM-dd HH:mm>`。省略格式串时使用默认格式。
>
> **长度限制**：最终文件名按 **UTF-8 字节数截断，上限 200 字节**（约 66 个汉字），超出部分会被裁掉，避免过长路径写入失败。
> 示例：

```bash
# 单 P：标题 + 清晰度
BBDown "BV1xx" -F "<videoTitle>[<dfn>]"
# 多 P：按序号子目录归档
BBDown "BV1xx" -M "<videoTitle>/[P<pageNumberWithZero>]<pageTitle>"
# 用发布日期组织目录
BBDown "BV1xx" -M "<publishDate:yyyy>/<publishDate:MMdd> <pageTitle>"
```

## 子命令

| 子命令          | 说明                                                                                                         |
| --------------- | ------------------------------------------------------------------------------------------------------------ |
| `login`         | 通过 APP 扫描二维码登录账号（默认 WEB；加 `--tv` 登录 TV，加 `--app` 登录 APP），凭据自动保存                |
| `login status`  | 查看 WEB / TV / APP 三个通道的登录状态，不发起扫码                                                           |
| `login refresh` | 用本地 `refresh_token` 续期 WEB Cookie                                                                       |
| `serve`         | 以服务器模式运行，提供带鉴权令牌的 REST JSON API 与可选 WebSocket 任务事件流（详见 [API.md](./docs/API.md)） |

### `login` 参数

| 参数    | 说明                               |
| ------- | ---------------------------------- |
| `--tv`  | 登录 TV 账号（默认登录 WEB 账号）  |
| `--app` | 登录 APP 账号（默认登录 WEB 账号） |

扫码登录的二维码图片写入 `login` 执行时所在目录的 `qrcode.png`，日志同时给出绝对路径；终端会打印一份二维码，登录结束（成功或过期）后删除图片。

### `login status`

一次输出 WEB / TV / APP 三个通道，各自标明本地是否持有凭据、服务端是否确认登录、账号昵称与等级、凭据签发时间：

```text
WEB 已登录    XXXXXXXXX（LV6 · 年度大会员）    凭据签发 2026-09-01 12:34
TV  凭据无效  本地 access_token 存在，服务端未认可
APP 未登录    本地无 access_token
```

四种状态的含义：`未登录` 表示本地没有该通道凭据；`已登录` 表示服务端确认登录；`凭据无效` 表示本地有凭据但服务端不认可（已过期或已失效）；`探测失败` 表示未能连上服务端，此时无法判断凭据是否仍然有效。WEB 通道在已登录时若服务端要求刷新 Cookie，状态行会附带 `Cookie 需要续期`。

`status` 一次处理整组通道，与 `--tv` / `--app` 的「选一个通道登录」冲突，不可同时使用。

### `login refresh`

用本地 `refresh_token` 向 passport 续期 WEB Cookie，成功后回写 `BBDown.data` 并打印打码后的 `SESSDATA`。本地无 Cookie 或无 `refresh_token` 时报错退出。仅 WEB 通道可续期（TV / APP 的 `access_token` 无对应续期接口）。

### `serve` 参数

| 参数                   | 简写   | 说明                                                                                                                                                                                                  |
| ---------------------- | ------ | ----------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------- |
| `--listen`             | `-l`   | 监听地址，默认 `http://127.0.0.1:23333`                                                                                                                                                               |
| `--serve-token`        | <br /> | serve 鉴权令牌；显式传入后才启用强制鉴权（HTTP 接口须带 `X-BBDown-Token` 头，WebSocket 握手 `/hubs/tasks` 用 `Sec-WebSocket-Protocol` 首值、另兼容 `?token=` 查询参数），未传入则默认免令牌开放并警告 |
| `--work-dir`           | <br /> | 所有任务的下载输出目录，请求中的同名字段会被忽略                                                                                                                                                      |
| `--api-host`           | <br /> | API 请求 Host，所有任务统一使用此值；请求体不能指定 host（防止凭据被导向外部服务器）                                                                                                                  |
| `--api-ep-host`        | <br /> | 番剧 / 影视 API 请求 Host，所有任务统一使用此值                                                                                                                                                       |
| `--api-tv-host`        | <br /> | TV 端 API 请求 Host，所有任务统一使用此值                                                                                                                                                             |
| `--cookie`             | <br /> | 所有任务统一使用的 Cookie（如 `SESSDATA`），留空回落本机 `BBDown.data`                                                                                                                                |
| `--access-token`       | <br /> | 所有任务统一使用的 `access_token`（TV / APP 接口），留空回落本机 `BBDown.data`                                                                                                                        |
| `--cors-origin`        | <br /> | 除回环来源（127.0.0.1 / localhost）外，额外允许该单一来源跨域调用 serve（CORS）                                                                                                                       |
| `--max-concurrent`     | <br /> | 同时下载的任务数上限，默认 0（不限制）；大于 0 时最多 N 个任务同时下载，其余按提交顺序排队                                                                                                            |
| `--aria2c`             | <br /> | 所有任务统一调用 aria2c 下载（需自行准备可执行文件）                                                                                                                                                  |
| `--ffmpeg-path`        | <br /> | 所有任务统一使用的 FFmpeg 路径，留空在 `PATH` 与程序目录查找                                                                                                                                          |
| `--mp4box-path`        | <br /> | 所有任务统一使用的 MP4Box 路径，留空在 `PATH` 与程序目录查找                                                                                                                                          |
| `--aria2c-path`        | <br /> | 所有任务统一使用的 aria2c 路径，留空在 `PATH` 与程序目录查找                                                                                                                                          |
| `--aria2c-args`        | <br /> | 所有任务统一使用的 aria2c 附加参数（详见脚注 [^aria2cargs]）                                                                                                                                          |
| `--post-process`       | <br /> | 所有任务统一使用的后处理程序路径，留空不启用                                                                                                                                                          |
| `--user-agent`         | <br /> | 所有任务统一使用的 user-agent，留空用默认值                                                                                                                                                           |
| `--debug`              | <br /> | 输出调试日志                                                                                                                                                                                          |
| `--file-pattern`       | <br /> | 所有任务统一使用的单 P 文件名模板，留空用默认值                                                                                                                                                       |
| `--multi-file-pattern` | <br /> | 所有任务统一使用的多 P 文件名模板，留空用默认值                                                                                                                                                       |
| `--webui`              | <br /> | 启用内嵌 WebUI：在同一监听端口一并托管前端（任意 `--listen` 均生效），无需单独部署 BBDown.WebUI；构建时未嵌入 dist 则启动告警并不托管前端                                                             |

```bash
# 以默认地址启动服务器（本地回环，免令牌）
BBDown serve
# 指定监听地址与工作目录（未传 --serve-token 则免令牌，仅警告）
BBDown serve -l http://0.0.0.0:23333 --work-dir "D:/Downloads"
# 启用内嵌 WebUI（前端与 API 同端口托管，访问 http://127.0.0.1:23333/ 即可使用）
BBDown serve --webui
# 显式指定令牌
BBDown serve --serve-token "你的令牌"
```

## 退出码

| 退出码 | 含义                                                |
| ------ | --------------------------------------------------- |
| `0`    | 全部成功                                            |
| `1`    | 存在下载失败的分 P                                  |
| `2`    | 所选分 P 全部为充电专属试看片段，已跳过，未产出文件 |
| `130`  | 用户取消（Ctrl+C）                                  |

> 退出码 `2` 表示：没有任何分 P 因真实故障失败，唯一原因是充电权限。若同时存在充电试看与真实下载失败，退出码为 `1`。
> 直播录制下，`Ctrl+Break` 表示「停录并合并」（正常结束，退出码 `0`）；`Ctrl+C` 表示「中断」（保留已写入分段、不合并，退出码 `130`）。
> `login status` 与 `login refresh` 的退出码独立于上表：`login status` 在至少一个通道被服务端确认登录时返回 `0`，其余情况（全部未登录、凭据无效或探测失败）返回 `1`；`login refresh` 在续期成功时返回 `0`，否则返回 `1`。

## 配置文件

BBDown 支持从配置文件读取参数，避免每次都在命令行重复输入。

- 默认读取程序目录下的 `BBDown.config`，也可通过 `--config` 指定其他路径。
- 配置文件每行一个参数（与命令行写法一致）
- 以 `#` 开头的行为注释。
- 视频地址也可写在配置文件里。
- 同一选项重复时以命令行为准。

```ini
# BBDown.config 示例
--api tv
--dfn-priority 1080P 高码率, 720P 流畅
--cookie SESSDATA=xxxxxx
# 也支持把地址写进配置文件
BV1uv411q7Mv
```

> 带空格的参数（如 `--dfn-priority 1080P 高码率`）在配置文件中直接按原样书写即可，BBDown 会自动按空格切分并去除引号。

## 服务器模式

`BBDown serve` 会在本地启动一个 HTTP 服务器，对外暴露任务增删查的 JSON API，适合与下载器面板、自动化脚本集成。完整接口定义、数据结构与请求示例见 **[API.md](./docs/API.md)**。

- **默认免令牌即可调用**，便于本机脚本使用；启动时若未通过 `--serve-token` 指定令牌，会打印警告提示暴露风险。
- **显式传入 `--serve-token` 后**，BBDown 强制要求令牌鉴权：所有访问均须携带 `X-BBDown-Token` 请求头（WebSocket 握手 `/hubs/tasks` 用 `Sec-WebSocket-Protocol` 子协议头，另兼容 `?token=` 查询参数），令牌不匹配一律返回 `401`。令牌须为 HTTP token 字符集。
- 服务器**默认仅对回环来源开放 CORS**（`127.0.0.1` / `localhost` 页面的跨源请求放行），其余来源需显式 `--cors-origin <url>` 指定。
- 需要跨机器访问时请自行加反向代理与 TLS，并显式指定 `serve -l http://0.0.0.0:23333`。

### 安全机制

- **SSRF 防护**：回调地址拒绝内网 / 回环地址；IPv4-mapped IPv6（如 `::ffff:169.254.169.254`）先归一化为 IPv4 再判定，云元数据地址无法绕过过滤；连接建立前二次校验。
- **凭据防外泄**：host / 下载输出目录由服务端启动参数固定，请求体无法覆盖，凭据不会被导向外部服务器；携带 Cookie 的请求另有凭据门拦截，仅允许发往官方域或配置的 host。
- **任务可中断**：取消令牌沿触网路径贯通，`Ctrl+C` 关停 serve 可中断排队中任务的解析与播放信息请求。
- **任务天然去重**：任务标识为 `ResourceId` 规范字符串（如 `av170001`、`season2539`、`fav100_200`），值相等自动去重。
- **安全回归测试**：认证矩阵与 SSRF 补漏用例随 CI 持续守护上述行为。

## 数据文件格式

### 凭据：`BBDown.data`

WEB / TV / APP 三类凭据**全部合并进**`BBDown.data`

由 `login`（默认 WEB）、`login --tv`、`login --app` 扫码登录后写入。对应类型未登录时其字段为 `null`

```json
{
    "cookie": "DedeUserID=xxx; DedeUserID__ckMd5=xxx; SESSDATA=xxx; bili_jct=xxx",
    "refresh_token": "WEB 登录时获取的刷新令牌",
    "ts": 1700000000,
    "tv_access_token": "TV 扫码登录获取的令牌（未登录为 null）",
    "tv_ts": 1700000000,
    "app_access_token": "APP 扫码登录获取的令牌（未登录为 null）",
    "app_ts": 1700000000
}
```

| 字段               | 类型    | 说明                              |
| ------------------ | ------- | --------------------------------- |
| `cookie`           | string? | 完整 Cookie 字符串                |
| `refresh_token`    | string? | 刷新令牌，用于主动续期 Cookie     |
| `ts`               | number? | WEB 凭据签发时间戳（Unix 秒）     |
| `tv_access_token`  | string? | TV 扫码登录获取的 `access_token`  |
| `tv_ts`            | number? | TV 凭据签发时间戳（Unix 秒）      |
| `app_access_token` | string? | APP 扫码登录获取的 `access_token` |
| `app_ts`           | number? | APP 凭据签发时间戳（Unix 秒）     |

### 下载归档记录：`BBDown.archives`

启用 `--save-records` 后写入，纯文本，**每行一条记录，字段以制表符（Tab，`\t`）分隔**：

```text
<aid>\t<cid>\t<保存路径>
```

| 字段         | 说明                                                                             |
| ------------ | -------------------------------------------------------------------------------- |
| `<aid>`      | 视频 av 号（数字字符串）                                                         |
| `<cid>`      | 分 P 的 cid                                                                      |
| `<保存路径>` | 该分 P 完整下载成功（含混流）后的本地文件路径；可选，记录被删/移动后会被重新下载 |

- 仅在该分 P 完整成功（含混流）后才**追加**写入；键为 `(aid, cid)`，同一视频不同分 P 互不干扰。
- 再次运行同一视频时，已记录且文件仍存在的分 P 会被跳过；文件被删 / 移走则视为未下载，重新下载。

## 常见问题

**Q：FLV 模式下** **`-q`** **怎么没生效？**

FLV 封装固定以最高清晰度请求播放地址，用户的清晰度优先级对它不生效；如需按清晰度选择，请使用默认的 **DASH** 封装，并通过 `-q` 指定。

**Q：TV 模式下竖屏视频只有 480P？**

`--api tv` 的 UGC 请求固定带 `is_proj=1`（竖屏 / 投影流），竖屏稿件按账号权限返回 720P / 1080P；该参数与登录无关，但可取的档位仍由账号权限决定（4K / 8K 需大会员）。番剧请求不带该参数。

**Q：aria2c 怎么用？**

下载 aria2c 二进制并放在 BBDown 同目录或 `PATH` 中，然后加 `--aria2c` 即可。可用 `--aria2c-args` 追加自定义参数（默认已含 `-x16 -s16 -j16 -k 5M`）。aria2c 子进程有 6 小时硬超时：进程僵死时自动杀进程并报错，与用户取消区分；启动失败（未安装 / 路径错误）会给出含指引的可读错误。

代理方面 aria2c 只读取环境变量 `http_proxy` / `https_proxy` / `all-proxy`（以及对应的 `no_proxy`），不读取 Windows 系统代理；其余下载通道使用系统代理设置。需要经代理下载时请为 aria2c 设置上述环境变量。

**Q：和原版 BBDown 有什么区别？**

本分支与原版的逐项对照见 [与原版 BBDown 的差异](#与原版-bbdown-的差异)：WBI 签名、serve 的 SSRF 防护与令牌鉴权、Downloader 下载引擎、直播录制 / 专栏导出 / 空间投稿 / 稍后再看、图形界面与 AOT 单文件发布。

**Q：WBI 签名解决什么问题？**

B 站 web 接口要求 WBI 签名，未签名的请求更容易触发风控。BBDown 对 playurl、view、字幕、空间列表均做标准 WBI 签名；未探测到账号时自动退化为不签名。

**Q：报错说「接口要求人机验证」怎么办？**

B 站对播放信息请求做了人机验证，此时响应里只有一个验证凭据而没有任何播放地址。BBDown 会按 `--max-retry` 退避重试；仍然报错时请稍后重试，或在浏览器打开该视频完成验证后再运行。

**Q：如何把 serve 安全地暴露到局域网 / 公网？**

请勿直接暴露到公网（令牌不验证调用方身份）。需要跨机器访问时，请用反向代理 + TLS（如 Caddy / Nginx）包裹，并显式 `serve -l http://0.0.0.0:23333`；仅本机脚本使用则保持默认回环监听即可。

## 致谢

- [nilaoda/BBDown](https://github.com/nilaoda/BBDown) 用于原版 BBDown：本项目由其衍生，登录、接口解析等核心设计沿袭自原作者 nilaoda。
- [aria2](https://github.com/aria2/aria2) 用于 aria2c 多线程下载。
- [Avalonia](https://github.com/AvaloniaUI/Avalonia) 用于 GUI 跨平台 UI 框架（含 Avalonia.Desktop、Avalonia.Fonts.Inter、Avalonia.Themes.Fluent）。
- [Downloader](https://github.com/bezzad/Downloader) 用于多线程分片下载。
- [FFmpeg](https://github.com/FFmpeg/FFmpeg) 用于音视频下载与混流。
- [GPAC](https://github.com/gpac/gpac) 用于 MP4Box 混流。
- [gRPC](https://github.com/grpc/grpc) 用于 APP 端接口协议。
- [Microsoft.Testing.Extensions.CodeCoverage](https://github.com/microsoft/testfx) 用于测试覆盖率统计。
- [Microsoft.Testing.Extensions.TrxReport](https://github.com/microsoft/testfx) 用于测试结果 TRX 报告。
- [protobuf](https://github.com/protocolbuffers/protobuf) 用于 APP 端 gRPC 消息序列化。
- [QRCoder](https://github.com/codebude/QRCoder) 用于生成扫码登录二维码。
- [System.CommandLine](https://github.com/dotnet/command-line-api) 用于命令行解析。
- [VC-LTL5](https://github.com/Chuyu-Team/VC-LTL5) 用于 Win7 兼容构建时静态消除 api-ms-win-crt 依赖。
- [xunit.v3](https://github.com/xunit/xunit) 用于单元测试。
- [YY-Thunks](https://github.com/Chuyu-Team/YY-Thunks) 用于 Win7 兼容构建时在链接期补齐旧系统缺失的 API。

## 许可证

本项目基于 [MIT](LICENSE) 许可证开源。

---

_BBDown 2.0 · 本项目不提供任何平台方内容，使用者的行为与后果由使用者自行负责，详见[免责声明](#免责声明)。_

[^selectpage]: 选择分 P 语法：

    - `all` 全部
    - `8` 单集
    - `1,2,5` 逗号列表
    - `3-5` 闭区间（含两端：3,4,5）；`3-3` 仅第 3 集
    - `16-` 开区间，到末集
    - `-22` 开区间，从首集到 22
    - `1,2,3-3,4-5,6-10,15-latest` 混合写法
    - `latest` / `new` 最后一集（最新一集）
    - `last` / `LAST` 倒数第二集
    - 关键字大小写不敏感；`latest` 可写作 `new`；越界数字自动夹紧到有效边界；非法项忽略并提醒
    - 以 `-` 开头的表达式需在命令行加引号：`-p "-22,25-27,33"`

[^aria2cargs]: 调用 aria2c 的附加参数，含空格的参数用引号包裹。默认参数包含 `-x16 -s16 -j16 -k 5M`。

[^encodingpriority]: 视频及音频编码的选择优先级，逗号分隔。例：`hevc,avc,flac,eac3,m4a`

[^dfnpriority]: 画质优先级，逗号分隔。例：`8K 超高清, 1080P 高码率, HDR 真彩, 杜比视界`

[^audioquality]: 音频档位优先级，逗号分隔。可填音质名或音质 id，匹配不分先后、去重后按下标赋权（写在前优先）。例：`杜比全景声, Hi-Res 无损, 192K` 或 `30250, 30251, 30280`。杜比全景声 / 杜比音效 / Hi-Res 无损需登录大会员 Cookie，否则接口不下发对应轨道；未指定时取各通道默认最高音质。

[^get]: 内容字符集默认 `avmsSCiAM`，字符含义见「下载内容」的对照表。`d` 走采样接口 `comment.bilibili.com/{cid}.xml`，只含热门弹幕（约千条）；`D` 逐段请求播放器分段接口（每段 360 秒）后合并，弹幕数远多于 `d`。`d` 与 `D` 同时给出时按 `D` 处理；`--with` 追加、`--without` 移除。

[^danmakuformats]: 指定需下载的弹幕格式，逗号分隔，默认全部下载（如 `xml,ass`）。

[^commentformats]: 指定评论导出格式，逗号分隔，默认同时导出 `json,txt`。`json` 为完整结构化数据（含每条评论的会员等级、点赞数、IP 属地、配图与楼中楼）；`txt` 为便于阅读的纯文本。注意未登录时接口不下发 `IP属地`，故 txt 中相应字段会缺失——属预期。

[^api]: 各通道特性：`web` 为常规网页接口（WBI 签名，UGC 需 Cookie）；`tv` 为 TV 端接口（需 TV access\_token，番剧 / 大会员内容）；`app` 为 APP 端 gRPC 接口（番剧仅 HEVC）；`intl` 为国际版接口（东南亚区域，需 access\_token）。番剧输入走 `intl` 需给出具体 `ep` 号。

[^stoponerror]: 遇到分 P 下载失败时立即停止，而不是继续下载其余分 P。默认继续，并在末尾汇总失败的分 P 后非零退出。

[^allowpreview]: UP 主的充电专属稿件，在当前账号没有充电权限时接口不会报错，而是照常返回成功并只下发几分钟的试看片段。BBDown 默认会在下载前识别并跳过（退出码 `2`），避免产出被报告为「下载成功」的残片。加此选项则保留试看片段，输出文件名带 `[试看]` 前缀以便与完整视频区分。登录一个已为该 UP 主充电的账号（`BBDown login`）即可正常下载完整视频，无需此选项。

[^postprocess]: 指定外部后处理进程（可执行文件路径）。下载完成后轨道文件会交给该进程处理，是否加密由处理方自行判断（无需处理时退出码 0 且无产物，原文件照常混流）；成功产物替换原文件参与混流，进程不可用或处理失败时静默保留原文件。本程序不感知其含义。完整协议见 [PROTOCOL.md](./docs/PROTOCOL.md)。

[^host]: 指定 BiliPlus host。使用 BiliPlus 需要 access\_token、不需要 cookie；解析服务器能够获取你账号的大部分权限，请谨慎使用！

[^ep-host]: 指定 BiliPlus EP host，用于代理 `api.bilibili.com/pgc/view/web/season`；大部分解析服务器不支持代理该接口。
