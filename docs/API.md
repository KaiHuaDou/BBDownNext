# JSON API

`BBDown serve` 启动本地 HTTP 服务器，提供任务增删查接口与 `/hubs/tasks` 事件流。

> **安全提示**：未传 `--serve-token` 时接口免令牌开放，即使监听非回环地址也只打印警告。令牌只拦截未授权调用，不验证调用方身份；输出目录、host 与凭据由启动参数固定，请求体无法覆盖。不要把 serve 直接暴露到公网，需要跨机器访问时加反向代理与 TLS。

## 启动

```bash
BBDown serve                                   # 默认 http://127.0.0.1:23333
BBDown serve -l http://0.0.0.0:23333 --work-dir "D:/Downloads"
BBDown serve --serve-token "your-token"
```

影响接口行为的启动参数：

| 参数               | 说明                                                          |
| ------------------ | ------------------------------------------------------------- |
| `--listen` / `-l`  | 监听地址，默认 `http://127.0.0.1:23333`                       |
| `--serve-token`    | 鉴权令牌，显式传入后才强制鉴权                                |
| `--work-dir`       | 所有任务的下载输出目录，请求中的同名字段被忽略                |
| `--api-host`       | API 请求 Host，请求体不能指定                                 |
| `--api-ep-host`    | 番剧 / 影视 API 请求 Host                                     |
| `--api-tv-host`    | TV 端 API 请求 Host                                           |
| `--cookie`         | 所有任务统一的 Cookie，留空回落 `BBDown.data`                 |
| `--access-token`   | 所有任务统一的 `access_token`，留空回落 `BBDown.data`         |
| `--cors-origin`    | 额外放行的单一跨域来源                                        |
| `--max-concurrent` | 同时下载的任务数上限，默认 `0` 不限制；其余任务按提交顺序排队 |
| `--webui`          | 在同一监听端口托管内嵌 WebUI                                  |

其余参数（工具路径、文件名模板、user-agent 等）见 README 的 `serve` 参数表。

## 鉴权与 CORS

- 未传 `--serve-token`：所有接口免令牌，`/healthz` 例外始终匿名放行
- 传入后：所有请求须带 `X-BBDown-Token: <token>`，缺失或错误返回 `401`
- WebSocket 握手用 `Sec-WebSocket-Protocol: <token>`（服务端回显所选子协议），非浏览器客户端另可用 `?token=`
- 令牌须为 HTTP token 字符集，否则浏览器无法将其作为子协议名发送
- CORS 只放行回环来源（`127.0.0.1` / `localhost`，端口与监听端口一致）；其他来源需 `--cors-origin`，按 `Origin` 校验而非目标地址
- 变更类端点只用 POST / DELETE，不暴露为 GET，避免与 CORS 叠加形成 CSRF

## 接口一览

任务标识 `{id}` 为 `ResourceId` 的规范字符串，见[任务标识](#任务标识)。

| 方法   | 路径                            | 说明                                              | 状态码                                       |
| ------ | ------------------------------- | ------------------------------------------------- | -------------------------------------------- |
| GET    | `/api/v1/tasks`                 | 运行中与已完成任务的快照                          | 200                                          |
| GET    | `/api/v1/tasks/running`         | 运行中任务                                        | 200                                          |
| GET    | `/api/v1/tasks/finished`        | 已完成任务                                        | 200                                          |
| GET    | `/api/v1/tasks/{id}`            | 指定任务                                          | 200 / 404                                    |
| POST   | `/api/v1/tasks`                 | 新增任务，`?mode=enqueue` 仅入暂停表              | 202 / 200 命中已有 / 400 非法 / 429 队列满   |
| POST   | `/api/v1/tasks/{id}/start`      | 启动暂停的任务                                    | 200 / 409 重复启动 / 404 不存在 / 429 队列满 |
| POST   | `/api/v1/tasks/{id}/stop`       | 取消运行中或排队中的任务                          | 200 / 404                                    |
| DELETE | `/api/v1/tasks/finished`        | 移除全部已完成任务                                | 200                                          |
| DELETE | `/api/v1/tasks/finished/failed` | 移除已失败（`IsSuccessful == false`）的已完成任务 | 200                                          |
| DELETE | `/api/v1/tasks/{id}`            | 移除指定任务                                      | 200                                          |
| GET    | `/healthz`                      | 存活状态与运行中任务数，匿名放行                  | 200                                          |

- `POST /api/v1/tasks` 受理成功返回 `202` 与 `Location: /api/v1/tasks/{id}`；同一资源在运行中时返回 `200` 与已有任务，不重复下载
- 响应体 `"输入有误"` 表示 URL 无法识别或资源不可解析；`url` 为空单独返回 `400`
- 队列写满返回 `429`，响应头 `Retry-After` 给出建议重试秒数
- `stop` 对直播间为「停止录制并合并」：已开录时按成功收尾，未开录时退化为取消任务

## 请求体

请求体为 `ServeRequestOptions`，是 `DownloadRequest` 的子集，只有 `url` 必填；字段名用 camelCase，反序列化不区分大小写。

```shell
curl -X POST -H 'Content-Type: application/json' \
  -d '{ "url": "BV1qt4y1X7TW", "pages": "1,2" }' \
  http://localhost:23333/api/v1/tasks
```

常用字段：

| 字段               | 说明                                                           |
| ------------------ | -------------------------------------------------------------- |
| `api`              | 解析通道，同 `--api`，默认 `web`                               |
| `content`          | 内容字符集，同 `--get`                                         |
| `mux`              | 混流方式，默认 `mpeg4`                                         |
| `encodingPriority` | 编码优先级，同 `-e`                                            |
| `dfnPriority`      | 画质优先级，同 `-q`                                            |
| `audioQuality`     | 音频档位优先级，同 `-aq`                                       |
| `pages`            | 分 P 选择，语法同 `-p`                                         |
| `liveQuality`      | 直播清晰度，默认原画                                           |
| `lang`             | 混流音频语言                                                   |
| `uposHost`         | 自定义 CDN 服务器                                              |
| `area`             | BiliPlus 区域，`hk` / `tw` / `th`                              |
| `commentCount`     | 评论条数，默认 `0`                                             |
| `commentSort`      | `hot` / `time`                                                 |
| `commentFormats`   | 评论导出格式，默认 `json,txt`                                  |
| `maxRetry`         | 每个下载项的重试次数，默认 `3`                                 |
| `delayPerPage`     | 分 P 间隔秒数，默认 `0`；非数字返回 `400`                      |
| `allowPreview`     | 保留充电专属稿件的试看片段                                     |
| `callBackWebHook`  | 任务完成后以 POST 向该地址回传 `DownloadTask` JSON；留空不回调 |

其余布尔字段与命令行同名选项对应：`singleThread`、`noForceHttp`、`noForceHost`、`allowPcdn`、`hideStreams`、`showAll`、`onlyShowInfo`、`videoAscending`、`audioAscending`、`encodingFirst`、`stopOnError`、`saveArchivesToFile`、`mtime`、`interactivePages`、`interactiveQuality`。

> 工具路径、`workDir`、`filePattern`、`multiFilePattern`、`useAria2c`、`userAgent`、`configFile`、`debug`、host 三项与凭据字段不在请求约定内，传入会被忽略，一律以启动参数为准。

## WebSocket 事件流

`/hubs/tasks` 始终开启，用于推送消息、进度与选项请求，无轮询端点。

- 鉴权与 Origin：无 `Origin` 头（脚本客户端）放行；等于 `--cors-origin` 或与监听端口一致的回环来源放行；其余跨源握手返回 `403`
- 连接上限：每 IP 最多 5 个并发连接，超出返回 `429`；单帧上限 64 KB，超出关闭连接
- 帧为 UTF-8 JSON 文本帧

客户端 → 服务端：

| `kind`         | 字段                            | 说明                                  |
| -------------- | ------------------------------- | ------------------------------------- |
| `subscribe`    | `taskId`                        | 订阅任务，订阅后立即收到一次进度快照  |
| `unsubscribe`  | `taskId`                        | 退订                                  |
| `submitChoice` | `taskId`、`requestId`、`choice` | 应答选项请求，`choice` 须属于选项集合 |
| `ping`         | —                               | 保活                                  |

服务端 → 客户端：

| `kind`         | 字段                        | 说明                                                                                               |
| -------------- | --------------------------- | -------------------------------------------------------------------------------------------------- |
| `event`        | `taskId`、`event`           | 事件，`type` 区分 `message` / `progressStart` / `progressSample` / `progressEnd` / `optionRequest` |
| `snapshot`     | `taskId`、`snapshot`        | 阶段内最新进度样本（`ratio` 0–1、`totalBytes`、`speed`、`detail`），阶段结束后清空                 |
| `choiceResult` | `requestId`、`ok`、`error?` | 选项应答结果，`ok=false` 表示任务不存在、选项非法或已应答                                          |
| `error`        | `error`                     | 订阅失败：任务不存在、已结束或未启用交互                                                           |

选项交互：下载链路遇到交互点抛出 `optionRequest`（含 `requestId`、`scope`、`prompt`、`options`、`deadline`、`defaultOptionId`），客户端回 `submitChoice`，服务端恢复工作流并回 `choiceResult`。超时（默认 5 分钟）或任务被停止时按取消收尾。

> 交互只接受枚举选项；任何已认证客户端都可应答任意任务的选项，适用于单用户或可信局域网。
> 无订阅者时交互选项回落为非交互默认值。

## 任务标识

任务标识为 `ResourceId` 的规范字符串，同时用于 JSON 的 `Id` 字段与路径参数。

| 类型                    | 标识                      |
| ----------------------- | ------------------------- |
| `av` 普通视频           | `av170001`                |
| `ep` 番剧单集           | `ep2539`                  |
| `season` 番剧整季       | `season2539`              |
| `cheeseEp` 课程单集     | `cheeseEp123`             |
| `cheeseSeason` 课程整季 | `cheeseSeason123`         |
| `fav` 收藏夹            | `fav100_200`              |
| `mediaList` 合集        | `mediaList789`            |
| `series` 系列           | `series789`               |
| `space` UP 主空间       | `space402787936`          |
| `watchLater` 稍后再看   | `watchLater`              |
| `live` 直播间           | `live502144`              |
| `cv` 专栏               | `cv5806746`               |
| `opus` 图文动态         | `opus1230485246732926996` |
| `readlist` 文集         | `readlist1234` / `rl1234` |
| `spaceOpus` 空间图文    | `spaceOpus402787936`      |
| `spaceAudio` 空间音频   | `spaceAudio402787936`     |
| `spaceDynamic` 空间动态 | `spaceDynamic402787936`   |
| `au` 单条音频           | `au123456`                |

> 裸数字与 `Aid` 字段不受支持。`Url` 使用命令行写法（`av` / `BV` / `ep` / `ss` 等），与规范标识不通用。

## 数据结构

### `DownloadTask`

| 属性                   | 类型                 | 说明                                                                    |
| ---------------------- | -------------------- | ----------------------------------------------------------------------- |
| `Id`                   | `string`             | 资源规范标识                                                            |
| `Url`                  | `string`             | 提交时的 URL                                                            |
| `TaskCreateTime`       | `long`               | 创建时间，Unix 毫秒                                                     |
| `Title`                | `string?`            | 视频标题                                                                |
| `Pic`                  | `string?`            | 封面链接                                                                |
| `VideoPubTime`         | `long?`              | 发布时间，Unix 秒                                                       |
| `TaskFinishTime`       | `long?`              | 完成时间，Unix 毫秒                                                     |
| `Progress`             | `double`             | 进度，0–1                                                               |
| `DownloadSpeed`        | `double`             | 字节每秒；下载中为最近一次速度，完成后为平均速度                        |
| `TotalDownloadedBytes` | `long`               | 已下载字节数，完成后略小于文件实际大小                                  |
| `ErrorMessage`         | `string?`            | 失败原因，本机绝对路径替换为 `<redacted-path>`                          |
| `IsSuccessful`         | `bool`               | 是否成功                                                                |
| `IsCancelled`          | `bool`               | 是否被取消；取消的任务 `IsSuccessful == false`                          |
| `Status`               | `string`             | `Pending` 待启动 / `Queued` 排队 / `Running` 下载中 / `Finished` 已结束 |
| `SavePaths`            | `Collection<string>` | 产物**文件名**集合，不含目录                                            |

### `DownloadTaskSnapshot`

| 属性       | 类型                          | 说明       |
| ---------- | ----------------------------- | ---------- |
| `Running`  | `IReadOnlyList<DownloadTask>` | 运行中任务 |
| `Finished` | `IReadOnlyList<DownloadTask>` | 已完成任务 |

### 请求字段定义

- `DownloadRequest`：[`BBDown.Core/Download/DownloadRequest.cs`](../BBDown.Core/Download/DownloadRequest.cs)
- `ServeRequestOptions`：[`BBDown/Serve/ServeRequestOptions.cs`](../BBDown/Serve/ServeRequestOptions.cs)

## 注意

- **进度偏差**：`TotalDownloadedBytes` 比实际文件略小，差额约等于 1 秒的下载量，小文件上比例更明显
- **并发控制**：默认不限并发，短时间大量提交会同时拉起多个下载。`--max-concurrent N` 可限制为最多 N 个任务同时下载，其余按提交顺序排队（`Queued`）；单个任务内部的分片并发不受此限。`202` 只表示受理，不代表已开始下载
- **断点续传**：临时文件为 `<目标路径>.download`，重跑同一命令即续传；服务端内容变化时自动删除临时文件重下
- **归档**：`--save-records` 以 `(aid, cid)` 为键，仅在分 P 完整成功（含混流）后写入；记录的文件被删除或移动后重新下载
- **重试**：`--max-retry` 为每个下载项的重试次数，默认 `3`。字幕、封面、弹幕、配音与评论耗尽后仅跳过该项，音视频与混流耗尽则该分 P 失败
- **充电试看**：无充电权限时接口照常返回成功但只下发试看片段，默认识别并跳过，任务 `IsSuccessful` 为 `false`；`allowPreview` 为 `true` 时保留片段，文件名带 `[试看]` 前缀
- **专栏导出**：专栏任务走独立链路，生效的内容字符为 `A`、`i`、`M`、`o`、`O`，其余字符失效并给出调试提示。默认内容集 `avmsSCiAM` 已含 `i`、`A`、`M`，即默认导出图片、Markdown 与 front matter
- **评论下载**：视频任务按 `aid` 去重抓取，多 P 同稿只抓一次；产物为与主文件同目录的 `<标题>.comments.json` / `<标题>.comments.txt`；`O` 会随评论条数线性放大请求量

## 示例

```shell
# 新增任务（BV / av / ep / ss 编号均可）
curl -X POST -H 'Content-Type: application/json' \
  -d '{ "url": "av170001" }' \
  http://localhost:23333/api/v1/tasks

# 专栏只导出图片，不写 Markdown
curl -X POST -H 'Content-Type: application/json' \
  -d '{ "url": "cv123", "content": "i" }' \
  http://localhost:23333/api/v1/tasks

# 带完成回调
curl -X POST -H 'Content-Type: application/json' \
  -d '{ "url": "BV1qt4y1X7TW", "callBackWebHook": "http://my-service.example.com/bbdown/callback" }' \
  http://localhost:23333/api/v1/tasks

# 查询
curl http://localhost:23333/api/v1/tasks
curl http://localhost:23333/api/v1/tasks/running
curl http://localhost:23333/api/v1/tasks/finished
curl http://localhost:23333/api/v1/tasks/av12345678

# 启动暂停的任务（以 ?mode=enqueue 提交后）
curl -X POST http://localhost:23333/api/v1/tasks/av12345678/start

# 取消任务
curl -X POST http://localhost:23333/api/v1/tasks/av12345678/stop

# 清理
curl -X DELETE http://localhost:23333/api/v1/tasks/finished
curl -X DELETE http://localhost:23333/api/v1/tasks/finished/failed
curl -X DELETE http://localhost:23333/api/v1/tasks/av12345678
```
