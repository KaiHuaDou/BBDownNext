> [!CAUTION]
>
> #### 免责声明
>
> 本项目与哔哩哔哩及其关联公司（以下统称「平台方」）无隶属、授权、合作或背书关系，不提供平台方内容，主程序不含解密能力。
>
> 本项目仅供个人学习、研究与非商业用途。请确认有权下载及使用目标内容，并遵守所在地法律法规与平台服务条款。开发者不承担因使用本工具产生的版权纠纷或法律责任；本项目按现状提供，不作任何担保。权利人认为本项目侵犯权益的，可通过 [Issues](https://github.com/KaiHuaDou/BBDownNext/issues) 联系，本项目将立即处理。

<h1 align="center">BBDown vNEXT</h1>

<p align="center">
nilaoda/BBDown 的增强分支，上游已归档。跨平台哔哩哔哩视频下载与解析工具，提供 CLI、GUI（Avalonia）与 HTTP API 服务器三种客户端。
</p>

<p align="center">
支持视频、番剧、课程、直播、专栏、文集、空间内容与稍后再看；DASH 与 FLV，8K / HDR / 杜比视界；多线程与断点续传。
</p>

<p align="center">
  <img alt=".NET" src="https://img.shields.io/badge/.NET-11.0-512BD4?logo=dotnet&logoColor=white" />
  <img alt="License" src="https://img.shields.io/badge/license-MIT-green.svg" />
  <a href="https://github.com/KaiHuaDou/BBDownNext/actions/workflows/ci.yml"><img alt="CI" src="https://github.com/KaiHuaDou/BBDownNext/actions/workflows/ci.yml/badge.svg" /></a>
  <a href="https://github.com/KaiHuaDou/BBDownNext/releases"><img alt="Release" src="https://img.shields.io/github/v/release/KaiHuaDou/BBDownNext?label=release" /></a>
  <img alt="Downloads" src="https://img.shields.io/github/downloads/KaiHuaDou/BBDownNext/total" />
  <a href="https://github.com/KaiHuaDou/BBDownNext/issues"><img alt="Issues" src="https://img.shields.io/github/issues/KaiHuaDou/BBDownNext" /></a>
  <a href="https://github.com/KaiHuaDou/BBDownNext/discussions"><img alt="Discussions" src="https://img.shields.io/badge/Discussions-%E5%BC%80%E5%90%AF-1EAEDB" /></a>
</p>

<p align="center">
  <a href="#特性">特性</a> ·
  <a href="#质量与维护">质量</a> ·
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

> 问题反馈与功能建议请前往 [Issues](https://github.com/KaiHuaDou/BBDownNext/issues)，使用交流请前往 [Discussions](https://github.com/KaiHuaDou/BBDownNext/discussions)。

---

## 为什么选择 BBDown vNEXT

- **下载可靠** · 多线程分片、断点续传、分片级重试；续传记录随临时文件保存，恢复时比对服务端大小，内容已变则重新下载。
- **CLI 精简** · 子命令仅 `login` 与 `serve`，视频、番剧、课程、直播、专栏、文集、空间与稍后再看均由根命令识别；裸编号与 b23.tv 短链可直接输入；下载内容由 `-g` / `-w` / `-W` 字符集表达。
- **三种客户端同核** · CLI、GUI 与 serve 共用 `BBDown.Core` 和同一份配置；逐集确认、选清晰度、选轨等交互由各宿主应答。
- **serve 自带安全** · SSRF 防护、CORS 默认仅回环、凭据门、令牌鉴权、限流与错误脱敏。
- **工程约束** · 依赖单向无环；`ResourceId` 为 closed 联合类型，分支缺失即编译失败；单文件与单方法设行数上限；测试运行于 Microsoft Testing Platform。
- **发布产物** · AOT 单文件，免装 .NET 运行时；另有 Windows 7 兼容产物与 musl 静态产物。
- **可扩展** · 外部后处理协议与插件示例。
- **可持续** · 严格分层与行数、类型约束从源头减少缺陷，功能持续更新，核心库可被其他项目复用；所有代码经人工审核。

## 特性

### 内容与来源

- 视频、番剧、课程、直播回放、收藏夹、合集与系列、UP 空间列表、稍后再看
- 空间音频逐条下载音频与歌词 `.lrc`，付费曲目未登录时取试听片段并提示；`au{数字}` 下载单条音频
- `-p` 选集：单集、列表、区间、`latest` / `last`；`-iap` 逐集确认
- 内容字符（`-g` / `-w` / `-W`，即 get ∪ with − without）：`a` 音频、`v` 视频、`d` 弹幕、`D` 全部弹幕、`s` 字幕、`S` AI 字幕、`o` 评论、`O` 全部评论、`c` 独立封面、`C` 封面嵌入、`m` 元数据、`A` 专栏 Markdown、`i` 专栏图片、`M` 专栏 YAML Frontmatter
- 专栏、文集、空间图文与空间动态导出 Markdown，图片可选本地下载

> `d` 取网页分段弹幕（每段上限 6000 条）；`D` 逐段请求 APP 分段接口，条数不受该上限约束。
> 空间动态页会同时下载其中的视频与转发内容；该接口当前不可用，见 [#2](https://github.com/KaiHuaDou/BBDownNext/issues/2)。

### 解析

- `--api` 单选通道：`web` / `tv` / `app` / `intl`；WEB 通道自动 WBI 签名；兼容 BiliPlus 代理
- `--info-only` 列出可用流；`-iaq` / `-iap` 交互选择清晰度与分 P，显示分辨率、编码、帧率、码率与估算体积

### 媒体与混流

- DASH 与 FLV；杜比视界、HDR、8K、高码率音视频
- `--mux`：`none` / `mpeg4`（默认）/ `mp4box` / `mkv`
- `-e` 编码优先级，`-q` 画质优先级
- 混流写入元数据与章节；多 P 写入分 P 序号与总集数；`mp4box` 编入配音与背景音轨
- 弹幕输出 XML 或 ASS；字幕与 AI 字幕按需下载
- `--post-process` 调起外部进程处理轨道文件，协议见 [PROTOCOL.md](./docs/PROTOCOL.md)

### 直播录制

- `live12345` 或直播间地址直接录制，短号换算真实房间号
- `--live-quality` 选清晰度，默认原画，可选蓝光、超清、高清、流畅、2K、4K、杜比
- `Ctrl+Break` 停录并合并分段；`Ctrl+C` 中断并保留分段，不合并

### 下载与可靠性

- 断点续传：续传记录随临时文件保存，恢复时比对服务端大小
- 分级重试：分片瞬态故障退避重试；每个下载项独立重试（默认额外 3 次）；非必要项耗尽后跳过，音视频与混流耗尽只影响该分 P
- `--single-thread` 限制并发；`--delay-per-page` 设分 P 间隔；`--max-retry` 设重试次数
- `--save-records` 记录已下载分 P 并跳过
- 进度条仅在实际下载音视频轨时显示，不干扰日志与交互输入

### 账号与配置

- `login` 扫码登录（WEB / TV / APP），凭据保存至 `BBDown.data`，支持 `refresh_token` 续期
- `-F` 单 P 文件名模板，`-M` 多 P 文件名模板，内置变量见 `--file-pattern` 帮助；配置文件 `BBDown.config`
- `--upos-host` 选择下载服务器：默认 `[coso1]`，支持 `[keep]`、`[keep-pcdn]`、`[name]` 内置节点与裸服务器地址
- 日志脱敏：Cookie、access\_token 与密钥不入日志
- 凭据门：携带 Cookie 的请求仅发往 B 站官方域，或 `--host` / `--ep-host` / `--tv-host` 指定的主机

### 客户端

- CLI：Windows / Linux / macOS，AOT 单文件
- GUI：Avalonia 单窗口，含任务队列与并发控制、WEB / TV / APP 三通道登录与状态展示、拖放输入、队列持久化、窗口尺寸记忆；交互选项在窗口内弹窗应答
- serve：JSON API 与 WebSocket 事件流，见 [API.md](./docs/API.md)；凭据由 `login` 写入 `BBDown.data`，任务请求不含凭据字段
- WebUI：`BBDown.WebUI`，未完成

### 插件与产物

- 示例插件 `Plugins/BBDown.Sample`，提供协议最小实现
- `win7-x64` 产物可在 Windows 7 运行，无需安装 .NET 运行时
- `linux-musl-x64` / `linux-musl-arm64` 为静态产物，无动态依赖，可直接放入容器

### 工程质量

- 三总线：`MessageBus` / `ProgressBus` / `AskBus`；Core 侧只有值对象消息与交互请求，展示与应答由宿主订阅
- 1200+ 单元测试，覆盖解析、混流、serve 安全
- 分层：下载能力集中在 `BBDown.Core`，CLI 与 serve 留在 `BBDown`，依赖单向成树（`just check-deps`）
- 规模约束：单文件 ≤ 384 行，单方法 ≤ 128 行（`just tokei`）
- `ResourceId` 17 个子类型（Av / Ep / Season / CheeseEp / CheeseSeason / Fav / MediaList / Series / Space / WatchLater / LiveRoom / OpusArticle / ReadList / SpaceOpus / SpaceAudio / SpaceDynamic / Audio），按类型分发
- 测试运行器为 Microsoft Testing Platform（xunit.v3 4.0.4），支持覆盖率与 Trx 报告
- C# 15，语法兼容 AOT，优先不可变 record

## 质量与维护

- **源头减少缺陷** · 解析、下载与混流集中在 `BBDown.Core`，依赖单向；行数、类型与依赖约束在编译期与 CI 阶段暴露问题，不等到运行期
- **持续更新** · 内容类型与接口适配持续跟进；新增能力以新选项与新内容字符加入，不改动既有命令与产物
- **代码基座** · `BBDown.Core` 不依赖宿主进程，CLI、GUI、serve 与插件示例均直接引用；其他 .NET 项目可按同一方式复用解析、下载、混流与三条总线
- **人工审核** · 所有合入的代码均经人工审核

## 与原版 BBDown 的差异

本仓库是 [nilaoda/BBDown](https://github.com/nilaoda/BBDown) 的增强分支。

| 维度         | 原版 nilaoda/BBDown      | 本分支                                                                                     |
| ------------ | ------------------------ | ------------------------------------------------------------------------------------------ |
| 登录与凭据   | `login` / `logintv` 分离 | 统一 `login`（`--tv` / `--app`），`refresh_token` 续期，单一 `BBDown.data`                 |
| 解析与风控   | 无 WBI 签名              | WBI 签名、`--api` 四通道、BiliPlus 代理                                                    |
| CLI 设计     | 散点子命令加多个布尔开关 | 子命令仅 `login` / `serve`，根命令识别输入，字符集表达内容                                 |
| 下载引擎     | 自研分片下载器与清单文件 | Downloader 库：分片级重试、断点续传、下载头统一注入                                        |
| 内容能力     | 视频与番剧               | 直播录制、专栏与图文导出、空间投稿、稍后再看、充电试看识别（退出码 2）、封面嵌入、mkv 混流 |
| serve        | `/add-task` 等散点端点   | `/api/v1/tasks` REST 与 WebSocket 事件流，含 SSRF、CORS、凭据门、限流与脱敏                |
| 客户端与发布 | 仅 CLI                   | CLI、GUI、serve 与 WebUI；AOT 单文件、Win7 兼容与 musl 静态产物                            |
| 工程与测试   | VSTest，测试较少         | 1200+ 单元测试、依赖单向无环、行数约束、日志脱敏                                           |

逐项对照与源码位置见 [docs/compared-to-upstream.md](./docs/compared-to-upstream.md)。

## 安装

- 发布版本：[Releases](https://github.com/KaiHuaDou/BBDownNext/releases)
- 构建版本：[Actions](https://github.com/KaiHuaDou/BBDownNext/actions)

Windows 7 使用 `BBDown-win7-x64` 产物，并先安装 [KB3140245](https://support.microsoft.com/help/3140245)（TLS 1.1 / 1.2）。

### NuGet

| 包名              | 类型     | 用途                                                     |
| ----------------- | -------- | -------------------------------------------------------- |
| `BBDownNext`      | 全局工具 | CLI，安装后命令为 `BBDown`                               |
| `BBDownNext.Core` | 类库     | 解析、下载、混流、直播录制等核心能力，可嵌入其他 .NET 项目 |

全局工具（目标框架 `net10.0` 与 `net11.0`，需 .NET 10 SDK 及以上）：

```bash
dotnet tool install -g BBDownNext
dotnet tool update -g BBDownNext
```

核心库（目标框架 `net10.0` 与 `net11.0`，AOT 兼容）：

```bash
dotnet add package BBDownNext.Core
```

用法与宿主集成见 [BBDown.Core/README.md](./BBDown.Core/README.md)。

### Docker

容器以 `serve` 模式常驻，镜像多阶段构建并自动嵌入 `BBDown.WebUI`；接口见 [API.md](./docs/API.md)。

使用根目录 [docker-compose.yml](./docker-compose.yml)：按文件内注释修改域名、令牌与凭据，再选择反向代理启动：

```bash
docker compose --profile caddy up -d --build
docker compose --profile nginx up -d --build
```

`caddy` 自动申请 HTTPS 证书；`nginx` 使用内嵌配置，证书自备，放在 `./certs`。

## 构建

需要 .NET SDK，版本以 `global.json` 为准（当前 `11.0.100`）。

```bash
git clone https://github.com/KaiHuaDou/BBDownNext.git --depth 1
cd BBDown
dotnet build -c Release
```

产物在各项目的 `bin/Release/<TFM>/` 下。

### AOT 单文件

```bash
dotnet publish BBDown -f net11.0 -r <RID> -c Release -o <DEST>
```

### Windows 7 兼容

```bash
dotnet publish BBDown -r win-x64 -c Release -o <DEST> -p:Win7Compatitable=true
```

各平台发布参数见 [ci.yml](https://github.com/KaiHuaDou/BBDownNext/blob/master/.github/workflows/ci.yml) 与 `macos.yml`（macOS 单独成工作流）。

### 图形界面

`BBDown.GUI` 目标框架 `net11.0-windows`，直接引用 `BBDown.Core`，独立运行，不需额外的 `BBDown.exe`。

```bash
dotnet build BBDown.GUI -c Release
```

产物在 `BBDown.GUI/bin/Release/net11.0-windows/` 下。

> 图形界面在 [ci.yml](https://github.com/KaiHuaDou/BBDownNext/blob/master/.github/workflows/ci.yml)（Windows / Linux，各 `x64` / `arm64`，Linux 仅 glibc）与 `macos.yml`（macOS）中构建自包含单文件产物并上传，可手动触发追加到最新 Release。Linux glibc 产物使用 Ubuntu 20.04 LTS sysroot 链接，需 glibc 2.31 及以上。Windows `x64` 另有 Win7 兼容包（`Win7Compatitable=true`，YY-Thunks 与 VC-LTL 静态补齐 CRT 依赖）；`win-arm64` 不提供 Win7 兼容版。

### Web 前端

`BBDown.WebUI` 为 serve 模式的前端（Vue 3 + Vite + TypeScript）：

```bash
cd BBDown.WebUI
pnpm install
pnpm dev        # 开发服务器
pnpm build      # 生产构建
pnpm test:unit  # 单元测试
pnpm lint       # 静态检查
pnpm fmt        # 格式化
```

> 前端经 REST 与 `/hubs/tasks` 的 WebSocket 事件流通信；任务列表与完成状态由推送驱动，无轮询。

## 依赖

| 依赖   | 必需     | 说明                                                          |
| ------ | -------- | ------------------------------------------------------------- |
| FFmpeg | 混流必需 | 在 `PATH` 与程序目录查找，可用 `--ffmpeg-path` 指定           |
| MP4Box | 可选     | `--mux mp4box` 时使用，可用 `--mp4box-path` 指定              |
| aria2c | 可选     | `--aria2c` 启用，可用 `--aria2c-path` 与 `--aria2c-args` 调整 |

> 专栏导出不经混流，无需 FFmpeg。

## 快速开始

以下为 CLI 用法，图形界面覆盖同一批内容类型。

```bash
BBDown "https://www.bilibili.com/video/BV16h4y137YS"    # 默认最高清晰度
BBDown "BV16h4y137YS" -i                                # 仅解析，列出可用流
BBDown "BV16h4y137YS" -W v                              # 仅下载音频
BBDown "BV16h4y137YS" -q "1080P 高码率" -e "avc,flac"   # 指定清晰度与编码
BBDown "BV16h4y137YS" -w c                              # 另存独立封面，并内嵌封面
BBDown "ep68540" --api tv                               # 番剧单集
BBDown "space402787936" -i                              # 列出 UP 主投稿，不下载
BBDown cv51908655                                       # 专栏导出 Markdown
BBDown opus1230485246732926996                          # 图文动态导出
BBDown "https://www.bilibili.com/read/readlist/rl75249" # 文集
BBDown "https://space.bilibili.com/213741/upload/opus"  # 空间图文
BBDown "https://space.bilibili.com/213741/upload/audio" # 空间音频
BBDown "au12345"                                        # 单条音频
BBDown "https://live.bilibili.com/12345"                # 直播录制，默认原画
BBDown "live12345" -lq 400                              # 指定直播清晰度
```

### 支持的输入

| 类型        | 输入                                                    | 说明                                                                                    |
| ----------- | ------------------------------------------------------- | --------------------------------------------------------------------------------------- |
| 视频        | 视频页 URL、`av{数字}`、`BV{字符}`、`b23.tv/...`        | 视频页可带 `?p=` 指定分 P                                                               |
| 番剧 / 影视 | `/bangumi/play/...`、`ep{数字}`、`ss{数字}`、`md{数字}` | `ep` 只下载该单集；`ss` 与 `md` 下载整季正片，不含 `section` 内容，可用 `-p` 指定具体集 |
| 课程        | `/cheese/...`                                           | 与番剧同一套选集规则                                                                    |
| 合集 / 系列 | 空间 `lists/` 页                                        | `business=space_collection` 为合集，`business=space_series` 为系列                      |
| 收藏夹      | 空间 `favlist` 页                                       |                                                                                         |
| 稍后再看    | `/watchlater/`、`/list/watchlater`、`?page=WatchLater`  | 整列表按添加顺序下载，多 P 按集拆分，支持 `-p` / `-iap`；接口私有，需登录 Cookie        |
| 空间投稿    | 空间首页、`/upload/video`、`space{mid}`、裸 `mid`       | 按发布时间倒序取全部稿件；课堂视频与无法解析的稿件跳过并告警                            |
| 专栏 / 图文 | `/opus/{id}`、`/read/cv{id}`、`opus{id}`、`cv{id}`      | 导出 Markdown，详见[专栏 / 图文导出](#专栏--图文导出)                                   |
| 文集        | `/read/readlist/rl{id}`、`rl{id}`                       | 逐篇导出，落在 `工作目录/文集名/`                                                       |
| 空间图文    | `/upload/opus`、`spaceOpus{mid}`                        | 仅取图文动态                                                                            |
| 空间动态    | `/dynamic`、`spaceDynamic{mid}`                         | 按动态类型分发，落在 `工作目录/UP 名/`                                                  |
| 空间音频    | `/upload/audio`、`spaceAudio{mid}`                      | 音频与歌词 `.lrc`                                                                       |
| 直播间      | `live.bilibili.com/{房间号}`、`live{房间号}`            | 短号换算真实房间号                                                                      |

> 裸数字按 `ep` 解析，不进入直播链路。
> 稍后再看的分享链接带 `bvid` / `oid` 参数时只下载该单个视频。
> 空间动态接口当前不稳定，获取列表阶段返回 412，暂不可用，见 [#2](https://github.com/KaiHuaDou/BBDownNext/issues/2)。

## 参数说明

### 解析模式

| 参数        | 简写 | 说明                                                                         |
| ----------- | ---- | ---------------------------------------------------------------------------- |
| `--api`     | `-a` | 解析通道：`web` / `tv` / `app` / `intl`，默认 `web`，忽略大小写（见 [^api]） |
| `--host`    |      | BiliPlus 代理 host（见 [^host] 与[接入 BiliPlus](#接入-biliplus)）            |
| `--ep-host` |      | BiliPlus EP host（见 [^ep-host]）                                            |
| `--tv-host` |      | TV 端接口 Host，用于代理 `api.snm0516.aisee.tv`                              |
| `--area`    |      | 区域代理的区域：`cn` / `hk` / `tw` / `th`；仅在 `--host` 指向代理且 `--api web / intl` 时生效 |

> `--api` 单选通道，`web` 之外按需携带对应凭据。番剧 / 课程在 `tv` 或 `intl` 下不可用时回退 `web`。

### 接入 BiliPlus

BiliPlus 指区域解析代理（BiliRoaming 节点或自建反代）：`--host` 把 playurl 请求发往代理（只写域名，不带 `https://`），`--area` 指定出口区域，`--access-token` 提供账号权限。代理能获取账号的大部分权限，只用可信节点。

```bash
# web 通道：指定香港出口
BBDown "BV16h4y137YS" --host <代理域名> --area hk --access-token <token>

# intl 通道：走代理的 INTL 网关，--area 省略时默认 th
BBDown "ep68540" --api intl --host <代理域名> --area tw --access-token <token>
```

- `area` 取值 `cn` / `hk` / `tw` / `th`，仅在 `--host` 非官方主站且通道为 `web` / `intl` 时生效，其余情况告警忽略。`web` 不带 `--area` 时只换主机；`intl` 不带 `--area` 时默认 `th`，`--host` 为官方主站时直连 `api.biliintl.com`。
- `web` / `intl` 不会从 `BBDown.data` 自动加载 token，需显式传 `--access-token`；`intl` 番剧需具体 `ep` 号，回退 `web` 时仍发往 `--host`。
- 番剧列表走 `--ep-host`（默认官方），多数公共代理不支持该接口，本机可达官方时保持默认。
- 本地 `BBDown.data` 或 `--cookie` 的 Cookie 会发往 `--host` / `--ep-host`，注意本地登录状态。保留代理下发的原始媒体地址可加 `--upos-host [keep]`。
- `serve` 模式由启动参数固定代理与凭据：`BBDown serve --api-host <代理域名> --access-token <token>`，请求体传 `"api": "web"`（或 `"intl"`）和 `"area": "hk"`。

### 清晰度与编码

| 参数                    | 简写   | 说明                                   |
| ----------------------- | ------ | -------------------------------------- |
| `--encoding-priority`   | `-e`   | 视频与音频编码优先级（见 [^encoding]） |
| `--dfn-priority`        | `-q`   | 画质优先级（见 [^dfn]）                |
| `--audio-quality`       | `-aq`  | 音频档位优先级（见 [^audioquality]）   |
| `--video-ascending`     | `-va`  | 视频升序，最小体积优先                 |
| `--audio-ascending`     | `-aa`  | 音频升序，最小体积优先                 |
| `--interactive-quality` | `-iaq` | 交互选择清晰度                         |
| `--hide-streams`        | `-hs`  | 不列出可用音视频流                     |
| `--info-only`           | `-i`   | 仅解析，不下载                         |
| `--all`                 |        | 列出全部分 P 标题                      |

> `-e` 与 `-q` 同时给出时以书写先后为准，写在前的优先；`-q` 只筛清晰度，编码仍由 `-e` 决定。
> DASH 先按 `-q` 请求一次，再以最高清晰度请求一次取原始画质轨，两次结果取并集，因此多一次播放地址请求。
> FLV 固定以最高清晰度请求播放地址，`-q` 对它不生效，只产出单一最高清流（仍可按 `-e` 选编码）。

### 下载内容

| 参数                 | 简写   | 说明                                                  |
| -------------------- | ------ | ----------------------------------------------------- |
| `--get`              | `-g`   | 指定下载内容字符集，默认 `avmsSCiAM`                  |
| `--with`             | `-w`   | 在 `--get` 基础上追加字符                             |
| `--without`          | `-W`   | 在 `--get` 与 `--with` 基础上移除字符                 |
| `--danmaku-formats`  | `-ddf` | 弹幕格式，默认 `xml,ass`                              |
| `--comments-count`   | `-cn`  | 评论区前 N 条，默认 `0`（不下载）                     |
| `--comments-sort`    | `-cs`  | 评论排序：`hot`（热度，默认）/ `time`（最新）         |
| `--comments-formats` | `-cf`  | 评论导出格式，默认 `json,txt`（见 [^commentformats]） |
| `--mux`              | `-m`   | 混流方式：`none` / `mpeg4`（默认）/ `mp4box` / `mkv`  |
| `--post-process`     |        | 外部后处理进程（见 [^postprocess]）                   |
| `--allow-preview`    | `-P`   | 保留充电专属稿件的试看片段（见 [^allowpreview]）      |
| `--lang`             | `-L`   | 混流音频语言代码，如 `chi`、`jpn`                     |
| `--mtime`            |        | 将混流产物的修改时间设为视频发布时间；无则保留        |

多个字符可连写（`-g av`、`-W sS`），也可重复选项（`-W s -W S`）；一个值内允许空格或逗号。

内容字符：

| 字符 | 含义                 | 字符 | 含义                     |
| ---- | -------------------- | ---- | ------------------------ |
| `a`  | 音频                 | `o`  | 评论                     |
| `v`  | 视频                 | `O`  | 全部评论（含楼中楼回复） |
| `c`  | 独立封面文件         | `C`  | 封面嵌入                 |
| `d`  | 弹幕（网页分段）     | `m`  | 元数据（标题、描述等）   |
| `D`  | 全部弹幕（APP 分段） | `A`  | 专栏 Markdown 文件       |
| `s`  | 字幕                 | `i`  | 专栏图片                 |
| `S`  | AI 字幕              | `M`  | 专栏 YAML Frontmatter    |

> 只有 `a` / `v` 与 `--info-only` 需要播放地址；`c` / `d` / `D` / `s` / `S` 各走自己的接口，`o` / `O` 由评论区接口产出。取不到播放地址（大会员、付费、区域限制等）不影响这些字符对应的产物。
> `d` 取 `<cid>.xml` 采样弹幕，约千条，只含热门；`D` 按 360 秒一段请求 APP 分段接口再合并，单段可达上万条，代价是每段一次请求。两者同时给出时按 `D` 处理，格式与失败跳过规则相同。

> 原版按用途划分的独立开关（仅音频、仅视频、无字幕等）已由内容字符表达，可用 `-g` / `-w` / `-W` 组合出同一效果。

### 直播录制

| 参数             | 简写  | 说明                                                                                                    |
| ---------------- | ----- | ------------------------------------------------------------------------------------------------------- |
| `--live-quality` | `-lq` | 清晰度：30000 杜比 / 20000 4K / 15000 2K / 10000 原画（默认）/ 400 蓝光 / 250 超清 / 150 高清 / 80 流畅 |

- `Ctrl+Break` 停录，分段合并为单个 `mp4`；`Ctrl+C` 中断录制，保留分段不合并
- 同一进程可并发录制多个直播间，`Ctrl+Break` 只停对应录制

> 未登录时服务端通常只给到 250。

### 专栏 / 图文导出

- 正文导出为 Markdown，Markdown 文件由字符 `A` 控制，`M` 控制 YAML Frontmatter
- 正文图片下载至 `<标题>/images/`，Markdown 以相对路径引用；顶部相册一并下载并置于文档最前
- `-W A` 只下载图片与评论，不写 Markdown；`-W i` 保留远程图片链接
- 内容含 `o` / `O` 时导出评论区，产物为同名的 `.comments.json` / `.comments.txt`；批量导出配合 `O` 请求量较大，建议控制 `--comments-count`

### 下载方式与性能

| 参数               | 简写     | 说明                                                        |
| ------------------ | -------- | ----------------------------------------------------------- |
| `--aria2c`         | `-aria2` | 调用 aria2c 下载，需自行准备可执行文件                      |
| `--aria2c-args`    |          | aria2c 附加参数（见 [^aria2cargs]）                         |
| `--single-thread`  | `-st`    | 单线程下载，用于不支持 Range 的服务器；不加则多线程         |
| `--delay-per-page` |          | 分 P 间隔秒数，默认 `0`                                     |
| `--max-retry`      |          | 每个下载项在首次尝试外的重试次数，默认 `3`                  |
| `--upos-host`      |          | 选择下载服务器，默认 `[coso1]`：`[keep]` 保留原地址，`[keep-pcdn]` 保留 PCDN，`[name]` 选内置节点，其他值直接替换 |
| `--no-force-http`  |          | 下载音视频时不把 HTTPS 降为 HTTP（默认降级）                |

### 账号与凭据

| 参数             | 简写     | 说明                                         |
| ---------------- | -------- | -------------------------------------------- |
| `--cookie`       | `-C`     | 字符串 Cookie，用于网页接口的会员内容        |
| `--access-token` | `-token` | `access_token`，用于 TV / APP 接口的会员内容 |
| `--user-agent`   | `-ua`    | 指定 user-agent，不指定则随机                |

### 文件、路径与调试

| 参数                   | 简写   | 说明                                                                 |
| ---------------------- | ------ | -------------------------------------------------------------------- |
| `--file-pattern`       | `-F`   | 单 P 文件名模板（见[文件名内置变量](#文件名内置变量)）               |
| `--multi-file-pattern` | `-M`   | 多 P 文件名模板，变量同 `--file-pattern`                             |
| `--pages`              | `-p`   | 选择分 P（见 [^selectpage]）                                         |
| `--interactive-pages`  | `-iap` | 逐集确认：`y` 要、`n` 不要、`a` 剩余全要、`q` 剩余全不要，回车为不要 |
| `--work-dir`           | `-cwd` | 下载输出目录；配置、归档与凭据仍在程序目录                           |
| `--ffmpeg-path`        |        | FFmpeg 路径                                                          |
| `--mp4box-path`        |        | MP4Box 路径                                                          |
| `--aria2c-path`        |        | aria2c 路径                                                          |
| `--save-records`       |        | 记录已下载分 P，后续跳过同一分 P                                     |
| `--stop-on-error`      |        | 分 P 失败即停止，默认继续并在末尾汇总失败项（见 [^stoponerror]）     |
| `--config`             | `-c`   | 指定配置文件，默认程序目录下的 `BBDown.config`                       |
| `--utf8-output`        |        | 标准输出或标准错误被重定向时，使用 UTF-8（无 BOM），默认保留原编码   |
| `--debug`              | `-D`   | 输出调试日志                                                         |

#### 文件名内置变量

单 P 默认文件名 `<videoTitle>`；多 P 默认文件名 `<videoTitle>/[P<pageNumberWithZero>]<pageTitle>`。

| 变量                   | 含义                                                                                |
| ---------------------- | ----------------------------------------------------------------------------------- |
| `<videoTitle>`         | 视频主标题                                                                          |
| `<pageNumber>`         | 分 P 序号，不补零                                                                   |
| `<pageNumberWithZero>` | 分 P 序号，按总 P 数位数补零                                                        |
| `<pageTitle>`          | 分 P 标题                                                                           |
| `<bvid>`               | BV 号                                                                               |
| `<aid>`                | aid                                                                                 |
| `<cid>`                | cid                                                                                 |
| `<dfn>`                | 清晰度名称，如 `1080P 高清`                                                         |
| `<res>`                | 分辨率，如 `1920x1080`                                                              |
| `<fps>`                | 帧率                                                                                |
| `<videoCodecs>`        | 视频编码，如 `HEVC`                                                                 |
| `<videoBandwidth>`     | 视频码率（bps）                                                                     |
| `<audioCodecs>`        | 音频编码，如 `M4A`                                                                  |
| `<audioBandwidth>`     | 音频码率（bps）                                                                     |
| `<ownerName>`          | UP 主名称                                                                           |
| `<ownerMid>`           | UP 主 mid                                                                           |
| `<publishDate>`        | 收藏夹 / 番剧 / 合集发布时间，默认 `yyyy-MM-dd_HH-mm-ss`，可写 `<publishDate:格式>` |
| `<videoDate>`          | 视频发布时间，格式规则同上                                                          |
| `<apiType>`            | API 类型：`WEB` / `TV` / `APP` / `INTL`                                             |

> 文件名按 UTF-8 字节数截断，上限 200 字节（约 66 个汉字），超出部分裁掉。
> 非法字符替换为 `_`，Windows 保留设备名前加 `_`，首尾空格与点清理。

```bash
BBDown "BV1xx" -F "<videoTitle>[<dfn>]"
BBDown "BV1xx" -M "<videoTitle>/[P<pageNumberWithZero>]<pageTitle>"
BBDown "BV1xx" -M "<publishDate:yyyy>/<publishDate:MMdd> <pageTitle>"
```

## 子命令

| 子命令          | 说明                                                       |
| --------------- | ---------------------------------------------------------- |
| `login`         | 扫码登录，默认 WEB，加 `--tv` 登录 TV，加 `--app` 登录 APP |
| `login status`  | 输出 WEB / TV / APP 三通道登录状态，不发起扫码             |
| `login refresh` | 用本地 `refresh_token` 续期 WEB Cookie                     |
| `serve`         | 服务器模式，见[服务器模式](#服务器模式)                    |

> `login status` 与 `login refresh` 处理整组通道，不能与 `--tv` / `--app` 同用。
> 扫码二维码写入执行目录的 `qrcode.png`，同时打印到终端，登录结束（成功或过期）后删除。

### `login status`

一次输出三个通道，每行含本地凭据是否存在、服务端是否确认登录、昵称与等级、凭据签发时间：

```text
WEB 已登录    XXXXXXXXX（LV6 · 年度大会员）    凭据签发 2026-09-01 12:34
TV  凭据无效  本地 access_token 存在，服务端未认可
APP 未登录    本地无 access_token
```

状态含义：`未登录` 为本地无该通道凭据；`已登录` 为服务端确认；`凭据无效` 为本地有凭据但服务端不认可；`探测失败` 为无法连接服务端。WEB 已登录且服务端要求刷新时，行尾追加 `Cookie 需要续期`。

退出码：至少一个通道被服务端确认登录返回 `0`，其余返回 `1`。

### `login refresh`

用本地 `refresh_token` 向 passport 续期 WEB Cookie，成功后回写 `BBDown.data` 并打印打码的 `SESSDATA`。无 Cookie 或无 `refresh_token` 时报错退出。TV / APP 的 `access_token` 无续期接口。

### `serve` 参数

| 参数                   | 简写 | 说明                                                  |
| ---------------------- | ---- | ----------------------------------------------------- |
| `--listen`             | `-l` | 监听地址，默认 `http://127.0.0.1:23333`               |
| `--serve-token`        |      | 鉴权令牌，显式传入后才强制鉴权                        |
| `--work-dir`           |      | 所有任务的下载输出目录，请求中的同名字段被忽略        |
| `--api-host`           |      | API 请求 Host，请求体不能指定                         |
| `--api-ep-host`        |      | 番剧 / 影视 API 请求 Host                             |
| `--api-tv-host`        |      | TV 端 API 请求 Host                                   |
| `--cookie`             |      | 所有任务统一的 Cookie，留空回落 `BBDown.data`         |
| `--access-token`       |      | 所有任务统一的 `access_token`，留空回落 `BBDown.data` |
| `--cors-origin`        |      | 额外放行的单一跨域来源                                |
| `--max-concurrent`     |      | 同时下载的任务数上限，默认 `0` 不限制                 |
| `--aria2c`             |      | 所有任务统一调用 aria2c                               |
| `--ffmpeg-path`        |      | FFmpeg 路径                                           |
| `--mp4box-path`        |      | MP4Box 路径                                           |
| `--aria2c-path`        |      | aria2c 路径                                           |
| `--aria2c-args`        |      | aria2c 附加参数                                       |
| `--post-process`       |      | 后处理程序路径，留空不启用                            |
| `--user-agent`         |      | 统一 user-agent，留空用默认值                         |
| `--file-pattern`       |      | 单 P 文件名模板，留空用默认值                         |
| `--multi-file-pattern` |      | 多 P 文件名模板，留空用默认值                         |
| `--webui`              |      | 在同一监听端口托管内嵌 WebUI                          |
| `--debug`              |      | 输出调试日志                                          |

```bash
BBDown serve                                  # 默认回环地址，免令牌
BBDown serve -l http://0.0.0.0:23333 --work-dir "D:/Downloads"
BBDown serve --webui                          # 前端与 API 同端口
BBDown serve --serve-token "your-token"       # 显式指定令牌
```

## 退出码

| 退出码 | 含义                                                |
| ------ | --------------------------------------------------- |
| `0`    | 全部成功                                            |
| `1`    | 存在下载失败的分 P                                  |
| `2`    | 所选分 P 全部为充电专属试看片段，已跳过，未产出文件 |
| `130`  | 用户取消                                            |

- 同时存在充电试看与真实失败时退出码为 `1`
- 直播录制：`Ctrl+Break` 为停录并合并，退出码 `0`；`Ctrl+C` 为中断，保留分段不合并，退出码 `130`

## 配置文件

- 默认读取程序目录下的 `BBDown.config`，可用 `--config` 指定其他路径
- 每行一个参数，写法与命令行一致；`#` 开头的行与空行跳过
- 视频地址也可写在配置文件中
- 命令行已给出的选项优先于配置文件

```ini
--api tv
--dfn-priority 1080P 高码率, 720P 流畅
--cookie SESSDATA=xxxxxx
BV1uv411q7Mv
```

> 选项与值以第一个空格分隔，值两端的引号会去掉，因此带空格的参数可原样书写。

## 服务器模式

`BBDown serve` 在本地启动 HTTP 服务器，提供任务增删查的 JSON API 与 `/hubs/tasks` 事件流，接口定义见 [API.md](./docs/API.md)。

- 未传 `--serve-token` 时免令牌开放，启动时打印警告；传入后所有接口强制令牌，HTTP 用 `X-BBDown-Token` 头，WebSocket 握手用 `Sec-WebSocket-Protocol` 首值，另兼容 `?token=`，缺失或错误返回 `401`
- CORS 默认只放行回环来源（`127.0.0.1` / `localhost`，端口与监听端口一致），其余来源需 `--cors-origin` 放行
- 跨机器访问请自行加反向代理与 TLS，并显式 `-l http://0.0.0.0:23333`

### 安全机制

- **SSRF 防护**：回调地址只允许公网 `http` / `https`，连接建立前对最终端点 IP 二次校验，IPv4-mapped IPv6 先归一化再判定
- **凭据不外泄**：host、下载目录与凭据由启动参数固定，请求体不含这些字段
- **任务可中断**：取消沿下载链路贯通，`Ctrl+C` 关停时中断排队中任务的解析与播放信息请求
- **任务去重**：任务标识为 `ResourceId` 规范字符串，值相等即命中已有任务

## 数据文件格式

### 凭据：`BBDown.data`

WEB / TV / APP 凭据合并存于一个 JSON 对象，由 `login`、`login --tv`、`login --app` 写入；未登录的通道字段为 `null`。

```json
{
    "cookie": "DedeUserID=xxx; DedeUserID__ckMd5=xxx; SESSDATA=xxx; bili_jct=xxx",
    "refresh_token": "WEB 登录获取的刷新令牌",
    "ts": 1700000000,
    "tv_access_token": "TV 登录获取的令牌",
    "tv_ts": 1700000000,
    "app_access_token": "APP 登录获取的令牌",
    "app_ts": 1700000000
}
```

| 字段               | 类型    | 说明                          |
| ------------------ | ------- | ----------------------------- |
| `cookie`           | string? | 完整 Cookie 字符串            |
| `refresh_token`    | string? | 刷新令牌，用于续期 Cookie     |
| `ts`               | number? | WEB 凭据签发时间戳（Unix 秒） |
| `tv_access_token`  | string? | TV 端 `access_token`          |
| `tv_ts`            | number? | TV 凭据签发时间戳（Unix 秒）  |
| `app_access_token` | string? | APP 端 `access_token`         |
| `app_ts`           | number? | APP 凭据签发时间戳（Unix 秒） |

> 类 Unix 系统写入权限为 `600`。

### 归档记录：`BBDown.archives`

启用 `--save-records` 后写入，纯文本，每行一条，字段以制表符分隔：

```text
<aid>\t<cid>\t<保存路径>
```

- 仅在分 P 完整成功（含混流）后追加；键为 `(aid, cid)`
- 再次运行同一视频时，已记录且文件仍存在的分 P 跳过；文件被删除或移动后重新下载
- 读写失败只告警，不影响该分 P 的下载结果

## 常见问题

**Q：FLV 模式下 `-q` 不生效？**

FLV 固定以最高清晰度请求播放地址，`-q` 对它不生效。需要按清晰度选择时用默认的 DASH 封装。

**Q：TV 模式下横屏视频带水印 / 竖屏视频只有 480P？**

`--api tv` 的 UGC 请求默认不带 `is_proj=1`，普通横屏稿件取无水印的 720P 源；响应为竖屏且最高只有 480P 时自动带 `is_proj=1` 重取。番剧请求不带该参数，档位由账号权限决定。

**Q：aria2c 如何使用？**

把 aria2c 放在 BBDown 同目录或 `PATH` 中，加 `--aria2c`。默认参数含 `-x16 -s16 -j16 -k 5M`，可用 `--aria2c-args` 追加。子进程有 6 小时硬超时，超时杀进程并按失败处理。

> aria2c 只读环境变量 `http_proxy` / `https_proxy` / `all-proxy` 与对应的 `no_proxy`，不读 Windows 系统代理；其余下载通道使用系统代理。

**Q：和原版 BBDown 有什么区别？**

见[与原版 BBDown 的差异](#与原版-bbdown-的差异)与 [docs/compared-to-upstream.md](./docs/compared-to-upstream.md)。

**Q：WBI 签名解决什么问题？**

B 站 web 接口要求 WBI 签名，未签名的请求更易触发风控。playurl、view、字幕与空间列表均做签名；未探测到账号时不签名。

**Q：报错「接口要求人机验证」怎么办？**

响应中没有播放地址，只有验证凭据。BBDown 按 `--max-retry` 退避重试；仍失败时稍后重试，或在浏览器打开该视频完成验证后再运行。

**Q：如何把 serve 暴露到局域网或公网？**

不要直接暴露到公网，令牌不验证调用方身份。需要跨机器访问时用反向代理加 TLS 包裹；仅本机脚本使用则保持默认回环监听。

## 致谢

- [nilaoda/BBDown](https://github.com/nilaoda/BBDown)：上游项目
- [aria2](https://github.com/aria2/aria2)：aria2c 多线程下载
- [Avalonia](https://github.com/AvaloniaUI/Avalonia)：GUI 框架
- [Downloader](https://github.com/bezzad/Downloader)：多线程分片下载
- [FFmpeg](https://github.com/FFmpeg/FFmpeg)：音视频处理与混流
- [GPAC](https://github.com/gpac/gpac)：MP4Box 混流
- [gRPC](https://github.com/grpc/grpc)：APP 端接口协议
- [protobuf](https://github.com/protocolbuffers/protobuf)：gRPC 消息序列化
- [Microsoft.Testing.Extensions.CodeCoverage](https://github.com/microsoft/testfx)：覆盖率统计
- [Microsoft.Testing.Extensions.TrxReport](https://github.com/microsoft/testfx)：Trx 报告
- [QRCoder](https://github.com/codebude/QRCoder)：登录二维码
- [System.CommandLine](https://github.com/dotnet/command-line-api)：命令行解析
- [VC-LTL5](https://github.com/Chuyu-Team/VC-LTL5)：Win7 兼容构建静态消除 CRT 依赖
- [xunit.v3](https://github.com/xunit/xunit)：单元测试
- [YY-Thunks](https://github.com/Chuyu-Team/YY-Thunks)：Win7 兼容构建补齐旧系统 API

## 许可证

本项目基于 [MIT](LICENSE) 许可证开源。

---

_BBDown 2.0 · 本项目不提供任何平台方内容，使用者的行为与后果由使用者自行负责，详见[免责声明](#免责声明)。_

[^selectpage]: 选择分 P：`all` 全部；`8` 单集；`1,2,5` 逗号列表；`3-5` 闭区间（含两端）；`16-` 到末集；`-22` 从首集到 22；可混合写法 `1,2,3-3,4-5,6-10,15-latest`；`latest` / `new` 为最后一集，`last` 为倒数第二集。

    关键字大小写不敏感；越界数字夹紧到有效边界；非法项忽略并提示。以 `-` 开头的表达式需加引号：`-p "-22,25-27,33"`。

[^aria2cargs]: aria2c 附加参数，含空格的值用引号包裹。默认含 `-x16 -s16 -j16 -k 5M`。

[^encoding]: 视频与音频编码优先级，逗号分隔，例：`hevc,avc,flac,eac3,m4a`。

[^dfn]: 画质优先级，逗号分隔，例：`8K 超高清, 1080P 高码率, HDR 真彩, 杜比视界`。

[^audioquality]: 音频档位优先级，逗号分隔，可填音质名或音质 id，写在前优先。例：`杜比全景声, Hi-Res 无损, 192K` 或 `30250, 30251, 30280`。杜比全景声、杜比音效与 Hi-Res 无损需大会员 Cookie；未指定时取各通道默认最高音质。

[^commentformats]: 评论导出格式，逗号分隔，默认 `json,txt`。`json` 含每条评论的等级、点赞数、IP 属地、配图与楼中楼；`txt` 为纯文本。未登录时接口不下发 IP 属地，`txt` 中该字段缺失。

[^api]: `web` 为网页接口（WBI 签名，UGC 需 Cookie）；`tv` 为 TV 端接口（需 TV `access_token`）；`app` 为 APP 端 gRPC 接口（番剧仅 HEVC）；`intl` 为国际版接口（东南亚区域，需 `access_token`，番剧需具体 `ep` 号）。

[^stoponerror]: 遇到分 P 失败即停止，不再下载其余分 P。默认继续，并在末尾汇总失败的分 P 后非零退出。

[^allowpreview]: 充电专属稿件在账号无充电权限时接口照常返回成功，只下发数分钟试看片段。BBDown 默认识别并跳过（退出码 `2`）；加此选项保留片段，文件名带 `[试看]` 前缀。登录已充电的账号即可下载完整视频。

[^postprocess]: 指定外部后处理进程，下载完成后轨道文件交给该进程处理；无需处理时退出码 0 且无产物，原文件照常混流；失败时保留原文件。协议见 [PROTOCOL.md](./docs/PROTOCOL.md)。

[^host]: 指定 BiliPlus host。使用 BiliPlus 需 `access_token`，不需 Cookie；解析服务器可获取账号的大部分权限，请谨慎使用。

[^ep-host]: 指定 BiliPlus EP host，用于代理 `api.bilibili.com/pgc/view/web/season`；多数解析服务器不支持代理该接口。
