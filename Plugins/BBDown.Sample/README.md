# BBDown.Sample

BBDown 外部后处理协议（[PROTOCOL.md](../../docs/PROTOCOL.md)）的示例插件与**模板**：主仓库内置，
作为新插件的起点。读取请求 JSON，将 `TrackPath` 复制到 `DestPath` 后以 0 退出，演示协议的成功产物路径。

## 目录结构

```
Plugins/BBDown.Sample/
├── BBDown.Sample.slnx              # 解决方案（主项目 + 测试）
├── BBDown.Sample/
│   ├── BBDown.Sample.csproj        # 主项目（.NET 11 + AOT 发布配置）
│   ├── Program.cs                  # 协议实现入口
│   └── SampleJsonContext.cs        # AOT 源生成上下文
├── BBDown.Sample.Tests/
│   ├── BBDown.Sample.Tests.csproj
│   └── ProtocolTests.cs            # 协议约定测试（字段严格相同）
├── Directory.Build.props           # 自带构建配置，阻断继承主仓库
├── Directory.Packages.props        # 自带中央包管理
├── global.json                     # 固定 SDK 版本 11.0.101
├── .editorconfig                   # 代码规范（与主仓库一致）
├── .gitignore                      # bin / obj 等
└── README.md
```

## 独立性

除 `BBDown.Core`（复用协议类型 `PostProcessRequest`）外，本模板不依赖主仓库任何构建配置：
自带 `Directory.Build.props` / `Directory.Packages.props` / `global.json`，MSBuild 向上查找时先命中本目录，
主仓库配置不生效。请求的源生成上下文 `SampleJsonContext` 在插件内定义，用于 AOT 反序列化。
复制为独立插件时可原样保留。

## 构建与测试

```bash
dotnet build Plugins/BBDown.Sample/BBDown.Sample.slnx -c Release
dotnet test  Plugins/BBDown.Sample/BBDown.Sample.slnx -c Release
dotnet publish Plugins/BBDown.Sample/BBDown.Sample/BBDown.Sample.csproj -c Release -r win-x64
```

产物为 `BBDown.Sample.exe`（AOT 单文件）。

## 使用

```bash
BBDown --post-process <BBDown.Sample.exe 路径> <视频链接>
```

## 行为

读取请求 JSON 并打印 `Aid` / `Cid` / `Kind` / `TrackPath` / `DestPath`，校验 `TrackPath` 存在后，
清理同名旧 `DestPath` 并把轨道复制到 `DestPath`，以退出码 0 结束——主程序据此用产物覆盖原轨参与混流。

| 退出码 | 场景 | 主程序行为 |
| ------ | ---- | ---------- |
| `0` | 产物已写入 `DestPath` | 产物覆盖原轨参与混流 |
| `0` | 不写 `DestPath` | 视为无需处理，原文件照常混流 |
| `1` | 轨道不存在或写产物失败 | 保留原文件，静默跳过 |
| `2` | 参数数量不对或请求 JSON 无法解析 | 保留原文件，静默跳过 |

实际插件把复制替换为解密或转码，并把产物写入 `DestPath` 后以 0 退出；无需处理时以 0 退出且不写 `DestPath`。
解密实现不受协议约束（密钥与加密信息由插件自行获取），安全边界见
[PROTOCOL.md](../../docs/PROTOCOL.md)「安全边界」节。

## 复制为新插件

1. 复制本目录为 `Plugins/<插件名>`，并把目录下的 `BBDown.Sample.slnx` / `BBDown.Sample.csproj`
   与 `InternalsVisibleTo` 同步改名（含目录名与 `AssemblyName` / `RootNamespace`）。
2. 在 `Program.cs` 中实现实际处理：取钥、解密或转码，把产物写入 `DestPath`。
3. 若独立成仓库，主仓库 `.gitignore` 的 `Plugins/*` 会忽略新目录，无需再开特例。
