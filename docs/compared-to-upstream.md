# 与原版 BBDown 的差异

本仓库是 [nilaoda/BBDown](https://github.com/nilaoda/BBDown) 的增强分支（fork，远程 `KaiHuaDou/BBDownNext`，上游已归档）。对照基准为原版上游主干的 README 与源码。

## 能力对照

| 维度         | 原版 nilaoda/BBDown                     | 本分支                                                                           |
| ------------ | --------------------------------------- | -------------------------------------------------------------------------------- |
| 子命令       | 主命令加 `logintv` 等离散命令           | `login`（含 `--tv` / `--app`、`status`、`refresh`）与 `serve` 两个子命令         |
| 登录         | WEB 扫码；TV 独立子命令；APP 需抓包     | WEB / TV / APP 三通道扫码，统一入口                                              |
| 凭据存储     | `BBDownTV.data` / `BBDownApp.data` 分离 | 单一 `BBDown.data`，三通道字段互不覆盖                                           |
| 登录态查询   | 无                                      | `login status` 输出三通道状态与凭据签发时间                                      |
| Cookie 续期  | 未实现                                  | 保存 `refresh_token`，下载前按需续期；`login refresh` 可显式续期                 |
| 解析通道     | 多个布尔开关                            | `--api` 单选 `web` / `tv` / `app` / `intl`                                       |
| WBI 签名     | 无                                      | playurl、view、字幕、空间列表均签名；未探测到账号时不签名                        |
| 下载内容表达 | 按用途划分的独立开关                    | `-g` / `-w` / `-W` 内容字符集，get ∪ with − without                              |
| 弹幕         | 只取采样 XML                            | `d` 取采样 XML；`D` 逐段请求 APP 分段接口后合并                                  |
| 下载引擎     | 自研分片下载器                          | Downloader 库：分片级重试、断点续传、下载头统一注入                              |
| 归档         | `--save-archives-to-file`，竖线分隔     | `--save-records`，`BBDown.archives` 以制表符分隔，键为 `(aid, cid)`              |
| 文件名       | 固定日期格式，无长度处理                | `<publishDate:格式>` / `<videoDate:格式>`；按 UTF-8 字节截断至 200 字节          |
| 内容类型     | 视频、番剧、课程                        | 另含直播录制、专栏与图文导出、文集、空间投稿、空间音频、稍后再看、单条音频       |
| 评论         | 无                                      | 内容字符 `o` / `O` 导出评论区，`O` 抓楼中楼                                      |
| 充电试看     | 无专门识别                              | 识别并跳过，全部为试看时退出码 `2`；`--allow-preview` 可保留片段                 |
| 外部后处理   | 无                                      | `--post-process` 调起外部进程处理轨道，协议见 [PROTOCOL.md](./PROTOCOL.md)       |
| serve 接口   | `/add-task` 等散点端点                  | `/api/v1/tasks` REST 与 `/hubs/tasks` 事件流，见 [API.md](./API.md)              |
| serve 安全   | 基础令牌，请求体基本透传                | 请求体收窄、host 与目录由服务端固定、SSRF 防护、CORS 限回环来源、限流            |
| 客户端       | 仅 CLI                                  | CLI、GUI（Avalonia）、serve 与 WebUI 前端                                        |
| 发布产物     | 无 AOT 产物                             | AOT 单文件，另有 Win7 兼容与 musl 静态产物                                       |
| 工程         | VSTest，测试较少                        | Microsoft Testing Platform、依赖单向无环、单文件与单方法行数上限、代码经人工审核 |

## 主要差异说明

### 登录与凭据

- 三通道共用一套扫码轮询编排，差异只在生成二维码、轮询与凭据落库环节。轮询接入取消与失败重试，单次失败不会中断登录
- WEB 登录从 query、`Set-Cookie` 与 crossDomain CookieContainer 合并出 `DedeUserID`、`DedeUserID__ckMd5`、`SESSDATA`、`bili_jct`
- 凭据合并为一个 JSON 文件，保存某一通道只更新对应字段
- WEB Cookie 续期仅在本地持有 `refresh_token` 时尝试，任一步失败回退原 Cookie，不阻断下载

> 旧格式（纯 Cookie 串、`access_token=` 前缀文本、`BBDownTV.data` 等分离文件）不被识别，按空凭据处理。

### 解析与签名

- `--api` 单选通道，取代原版多个布尔开关的隐式优先级
- WBI 签名覆盖 playurl、view、字幕播放器信息与空间稿件列表
- DASH 先按 `-q` 请求一次，再以最高清晰度请求一次取原始画质轨，两次结果取并集
- FLV 固定以最高清晰度请求，`-q` 对其不生效
- 课程输入直接取 `season_id` 拉整季，省去先取首集的请求；`status == 2` 的锁定分集被过滤

### 内容能力

- 直播：独立录制链路，不经混流主干；分段写入后按编码选择 bitstream filter 合并。短号换算真实房间号，断流退避重连，CDN 失败切换
- 专栏与图文：根命令识别专栏地址后分流到导出链路，不经播放地址与混流；正文图片下载到 `<标题>/images/`，顶部相册置于文档最前
- 空间投稿、空间音频、空间动态与文集：按各自接口逐项下载，单项失败跳过并告警
- 稍后再看：整个列表按添加顺序作为大列表下载，多 P 按集拆分
- 充电试看：稿件标记为充电专属且播放地址时长明显短于标称时长时判定，重试不会改变结果，故不参与重试

### 下载与文件

- 断点续传由 Downloader 库实现，续传记录随 `<路径>.download` 临时文件保存；服务端内容变化时重新下载
- 每个下载项独立重试，非必要项耗尽只跳过该项，音视频与混流耗尽则该分 P 失败
- 文件名按 UTF-8 字节截断至 200 字节，非法字符替换、Windows 保留设备名处理、首尾空格与点清理
- 归档仅在分 P 完整成功（含混流）后写入；记录的文件被删除或移动后重新下载

### serve

- 请求体为客户端可提交字段的子集，host、输出目录与凭据由启动参数固定，请求无法覆盖
- 回调地址只允许公网 `http` / `https`，连接建立前对最终端点 IP 二次校验
- 变更类端点只用 POST / DELETE；CORS 默认只放行回环来源
- 任务标识为 `ResourceId` 规范字符串，值相等即去重
- `--max-concurrent` 限制同时下载的任务数，其余按提交顺序排队

### 发布与平台

- AOT 单文件发布，不依赖 .NET 运行时
- Windows `x64` 另有 Win7 兼容产物，链接期补齐旧系统缺失 API 并静态消除 CRT 依赖
- `linux-musl-x64` / `linux-musl-arm64` 为静态产物，可直接放入容器
- 图形界面为独立项目，直接引用 `BBDown.Core`，不经子进程调用 CLI

## 升级注意

- **凭据**：旧凭据文件与旧纯文本格式不被识别，需重新 `login`
- **归档**：旧竖线格式不被识别；选项名由 `--save-archives-to-file` 改为 `--save-records`
- **子命令**：`logintv` 合并为 `login --tv`；专栏不再有独立子命令，由根命令识别
- **交互选项**：`--interactive` / `-ia` 改为 `--interactive-quality` / `-iaq`；`--select-page` 改为 `--pages`；serve 请求字段由 `selectPage` 改为 `pages`
- **serve 接口**：任务创建与清理为 POST / DELETE，查询为 GET
- **CORS**：默认只放行与监听端口一致的回环来源，其余来源需 `--cors-origin`
- **解密**：内置 `--drm-key` 已移除，改由外部进程经 `--post-process` 协议处理
