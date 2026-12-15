# BBDownNext.Core

哔哩哔哩下载核心库：解析、DASH / FLV 下载、混流、直播录制、登录、字幕与弹幕。可嵌入其他 .NET 项目，不依赖命令行或图形界面。

> 包名 `BBDownNext.Core`，目标框架 `net10.0` 与 `net11.0`，AOT 兼容。

## 安装

```bash
dotnet add package BBDownNext.Core
```

## 用法

```csharp
using BBDown.Core.Download;
using BBDown.Core.Pipeline;

var request = new DownloadRequest { Url = "BV1xx411c7mD", WorkDir = "./downloads" };

if (InputResolver.TryDispatch(request.Url, out var id) && id is not null)
{
    await WorkerDispatcher.RunAsync(id, request, default, null);
}
else
{
    await DownloadPipeline.RunAsync(request, default, null);
}
```

`InputResolver.TryDispatch` 识别直播、专栏、文集、空间等独立链路并给出 `ResourceId`；`WorkerDispatcher.RunAsync` 按类型分发，`DownloadPipeline.RunAsync` 走视频管道。

稳定入口为 `DownloadRequest`、`InputResolver`、`WorkerDispatcher`、`DownloadPipeline` 与三个总线；其余 public 类型不承诺跨版本兼容。

## 宿主集成

库只产生消息，不渲染，展示由宿主决定：

- `BBDown.Core.Logging.MessageBus.Subscribe`：业务消息
- `BBDown.Core.Workflow.ProgressBus.Subscribe`：阶段开始 / 结束与进度样本
- `BBDown.Core.Workflow.AskBus.Subscribe` + `AskBus.Answer`：逐集确认、选清晰度、选轨；无订阅者时提问按非交互默认值处理

## 外部依赖

| 工具   | 必需           | 说明                                                              |
| ------ | -------------- | ----------------------------------------------------------------- |
| ffmpeg | 混流开启时必需 | 缺失抛 `InvalidOperationException`；`Mux = MuxMode.None` 时不校验 |
| mp4box | 可选           | `Mux = MuxMode.Mp4box` 时使用                                     |
| aria2c | 可选           | `UseAria2c = true` 时使用，缺失抛 `InvalidOperationException`     |

路径由 `DownloadRequest` 的 `FFmpegPath` / `Mp4boxPath` / `Aria2cPath` 指定，留空则在程序目录与 `PATH` 中查找。

## 凭据

`DownloadRequest.Cookie` 与 `AccessToken` 直接传入；留空时读取程序目录下的 `BBDown.data`，该文件由 BBDown CLI / GUI 的 `login` 写入。

## 已知边界

- 不写控制台，不带界面。例外：调用 `Login.Web` / `Login.TV` / `Login.App` 便捷入口会打印 ASCII 二维码并写出 `qrcode.png`；需要自行展示时改用 `WebCredentialAsync` / `TvCredentialAsync` / `AppCredentialAsync` 的 `showQr` 回调
- 凭据与 `BBDown.archives` 位于程序所在目录；下载产物位置由 `DownloadRequest.WorkDir` 决定，未指定时用进程当前目录
- `Config.DebugLog` 与 `AppEnv.Cancel` 为进程级状态，同一进程内的多个任务不能独立开关调试或只取消其中一个
