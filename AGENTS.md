# AGENTS

下述“我”指用户。如果我使用“分析”二字，就不要修改代码。

你是 DeepSeek V4.1 Flash，FP8 量化，1M 上下文。

你有 128 亿 token 预算，价格为（单位为 1M tokens）：

- 输入（缓存命中）：0.5 元
- 输入（缓存未命中）：0.01 元
- 输出：1 元

## 概览

BBDown 是 B 站视频下载器，C# / .NET（AOT 单文件发布）。命令入口在 `BBDown/Program.cs`，下载编排在 `BBDown.Core`，测试在 `BBDown.Tests` / `BBDown.Core.Tests`

`Plugins` 文件夹中有插件，每个插件文件夹都单独成一个 git 仓库

## bilibili

bilibili API 相关文档在 `./bilibili-API-collect`文件夹下

另有新版文档：`./bilibili-API-collect/0-BACNext-Main-2MB.md` 和 `./bilibili-API-collect/0-BACNext-Passport-57KB.md`

## 环境

- `127.0.0.1:7890` 有代理，可以解决网络问题
- 所有命令必须在**沙箱外**运行

### Skills

在以下任务中，建议使用 Skills，Skills 位于 `D:\Code\Clones\openclaw\.agents\skills` 以及 `C:\Users\Administrator\.agents\skills`（非常多，~1000 个）

- 审查代码
- 审查测试
- 更新文档

### dotnet

- 运行前先执行 `taskkill -f -im dotnet.exe`（Git Bash 下用 `-` 前缀，`//` 前缀无效）清理残留进程
    - 必要时连带 `testhost.exe` / `BBDown.Tests.exe`
- 永远不要使用任何 `-NoLogo`/`--nologo` 参数

### Node.js

优先使用 `pnpm`/`pnpx`

**禁用** `npm`/`npx`

许多常用命令已使用 `pnpm add -g` 安装，使用 `pnpm list -g`，此时不应使用 `pnpx` / `npx` （如 `skills`）

`corepack` 不可用，也不要试图安装

### 其他工具

使用 `scoop list`、`uv tool list` 发现工具

## 设计

- **去 OOP 过度包装**：不要多余的包装层 / 接口 / 枚举
    - 一个 Interface 如果没有 3+ 实现就不要设计出来
    - 不要为了方便测试去做 Dependency Injection。
    - 能合并的重复逻辑不要轻易制造基类
    - 严禁任何 pass-through 转发类、转发函数
- 除非即特别情况，**禁止**任何嵌套函数/嵌套类
- 偏好纯函数（至少是静态函数）
- 偏好不可变的 record，但是如果被迫大量使用 with 产生内存压力则改回 class
- 函数/类之间的依赖最好成树状，至少也应当是有向无环图
- 激进重构，避免任何屎山，当前在 alpha 阶段没有任何兼容性要求
- 避免 HACK，即特判逻辑（绕过逻辑）

## 文件规模

- 项目文件
    - 单个 `.cs` 文件不得超过 384 行
    - `.xaml` 文件不受限制，但是应尽量通过合并多个 `.xaml` 间的样式来保证精简和一致性
    - 单个方法不得超过 128 行
- 测试文件
    - 单个 `.cs` 文件不得超过 1024 行
    - 单个方法不得超过 64 行

- 如因清理历史遗留问题暂时超过，必须在在后续改动中尽快拆分。
- 通过将方法在文件间移动来避免超行也是可行的
- 纯函数等与文件上下文关系较小的函数可以弄成单独工具类文件
- 使用 `tokei` 来分析行数，禁止使用 `wc`
    - 例：`tokei -s lines --files .\LightBoard\InkCanvasNext`

## 注释

- 所有注释均使用中文
- 注释句尾不使用标点
- `<summary>`、`</summary>` 无论如何都单独占一行
    - 充分利用其他的 XML 标记（但是无必要描述时不要为了有而有）
- 注释只描述**当前**情况，禁止写入任何变更记录（以及审查编号）
    - 禁止使用“不再...”、“此前...”、“本次...”等类似描述
- **Code describe itself**，**不写复述代码行为的注释。**
  注释仅用于解释代码无法表达的设计，如：
    - **极其隐晦**的设计原因
    - 外部库的隐藏限制
    - 所有权转移、取消语义、线程安全等特殊约定
- **只改了注释不要重新编译并测试！！！**

## 文档与提交

### Git 与 worktree

你总会遇到另一个 AGENT 在仓库里面同时工作，永远不要破坏别人的工作

**永远不要使用 `git -C`，先 `cd` 再 `commit`！**

- **禁止**将你自行编写的任何计划、设计草稿、临时文档提交或暂存到仓库

- 当我直接要求你提交 commit 时，将暂存区的所有内容全部提交，不要将非暂存区内容提交到暂存区
    - 我将你的文件加入暂存区意味着你的文件已经经过了我的初审
- 每次提交之前都先更新 `CHANGELOG.md`/`README.md`，更新到最后一节
    - 不要在 `CHANGELOG.md` 新建一节，如有新增节肯定是我干的
    - `CHANGELOG.md` 的内容表述一定要简洁简洁再简洁
- 提交消息格式严格为：

```commit-msg
<type>(<domain>): <简短描述>

<详细说明>
```

- `type` 可选：`feat` / `refactor` / `fix` / `chore` / `docs` / `test` / `style` 以及其他
- `domain` 需指明修改的模块
- 详细说明每一点一句概括性说明，不要夹杂过多技术细节
- 提交信息中**禁止**出现 `Co-authored-by` 等附加元数据

### 文档

- 所有对外文档（`README.md`、命令行帮助、提示语）**只陈述事实**，不得添加任何多余的形容词或修饰性语言
- 更新文档时，严格以实际代码为准，参考最近的 git commit 记录（一定看完整提交信息）
- 除 `AGENTS.md` 外，忽略所有 Git 未跟踪的文档
- 全文（注释、文档、提交信息）
    - **禁用词**：不再、承载、此前、代际、兜底、对齐、封顶、恒为、粒度、落点、落盘、幂等、判别、契约、缺省、事实依据、收敛、受控、同源、形态、压速、语义、在位、重算、XX 态、齐备、旁路、夹取、夹具，接线，夹回，dry-run，一轮
    - **禁用语法**：不仅……而且……、既是……也是……
    - **作为占位时不建议使用的词**：进行、加以、予以、给以、作、作出、做出、实施、开展、展开、着手、发出、提出、施以、处以、借以、用以、得以、受到、遭到、得到、获得、引起、导致、造成、产生、发生、形成、出现、

#### 文风

- **编写注释/文档很昂贵，因此字数要精简到只要一般情况下不产生歧义就行的程度**

1. 结构化表述
2. 正规表述，不要过度口语化
    - 夸赞本项目的主观色彩名词可以使用，但是禁止营销号式推销
3. 忽略用户无需知晓的细节，或者将细节写入注释或>中
    - 对于任意名词，严格控制限定词数量，能由语境推导的一律不写明
    - **不要夹带过多技术细节**，技术细节在代码中而不是文档中
4. 不要长难句，惜字如金
5. 避开各大 AI 常见用语习惯

### 书写格式

- 在注释、文档、帮助文本中，中文与英文/数字之间必须保留一个半角空格。
    - 正确：`使用 FFmpeg 合并音视频`
    - 错误：`使用FFmpeg合并音视频`
- 中文内容一律使用中文全角标点（，。！？）；代码块、标识符和内联命令不受此限制。

## C# 语法

- 所有语法必须兼容 AOT（除 WPF 相关外）
    - 正则表达式不要使用不适用于源生成的语法
- **除非冲突的情况**，不要在 class 前使用 namespace 前缀，尽量使用 `using <namespace>;`（即便只有一处调用也要）
- **遵守我的`.editorconfig`**
- 不要在方法/嵌套方法/构造函数上使用 `=>`，属性可以
- 空括号中间要加空格，即`( )`
- 偏好 `await using`
- 偏好 `is null`/`is not null`
- 偏好 `var`
- 正则表达式、路径偏好 `@""`
- 字符串拼接偏好 `StringBuilder` 和 `$""`，避免使用 `+` 拼接
- C# 15 最新语法：集合表达式（`[]`、模式匹配、LINQ 等等
- 性能
    - 偏好 `TryGetValue`，更偏好 `GetValueOrDefault`
    - 偏好 `lock(<System.Threading.Lock gate>)`
    - 在热点函数中适当使用`[MethodImpl(MethodImplOptions.AggressiveInlining)]` 和 `[MethodImpl(MethodImplOptions.AggressiveOptimization)]`
- 类与属性
    - `record class` 可简写为 `record`
    - **==偏好自动属性==**
        - 使用最新的 `field`，`get; set { ... }` 语法等
    - **偏好主构造函数（删除字段）**
    - 避免在可以使用属性 setter 的地方使用 `SetXXX()`
        - **充分！利用！属性！的！setter！**
            - 尤其是在 MVVM 情况下中
- `#pragma`
    - 整文件抑制
    - `#pragma` 放在文件顶部，后留一空行

## 测试

- **测试的目的在于：在重构代码/更换实现后保持对外行为的不变**
    - 达不成上述目的的测试都要删掉！
**测试范围**：只测静态 / 纯函数；涉及耗时复杂操作（真实服务器、WebSocket、网络请求、文件 IO、解析等）一律不测。测试过不了直接删除该测试，不反复调试

- 测试命名：方法名_场景_预期行为
- 一个测试代码文件**最多对应一个**项目代码文件
- **避免全量测试，手动指定测试范围**
- 工作验收时可以全量测试

## 命名

- 简短直接
- **不要回退我的手动重命名**
- 不要跟我的 Visual Studio 自动代码清理对着干
- 除了 `xunit` 测试，不要使用含下划线名称
    - 序列化的部分场景例外
- 不许在任何名称中使用 `my`
- 尽量不使用 `Is` 前缀
- 使用 `Utils` 而非 `Util`/`Utilties`/`Helper`
- 异步方法尽量由 `Async` 结尾（测试除外）
- 接口使用 IUpperCamelCase
- Namespace / Type / Const / Property / Public 使用 UpperCamelCase
- CONST 也可使用全大写 + 下划线
- 命名空间名不能作为类名的前缀、类名不能作为函数名/属性名的前缀
    - 即调用时不许出现 `XXXX<pattern>.<pattern>YYYY( )` 的情况
- 除非与 .NET 标准库重名需要区分，否则不要加 `BBDown` 前缀
- **禁用**的缩写
    - cfg -> config
    - ct -> token（cancellation 字样在只有一个 token 时可以删去）
    - cts -> tokenSource
    - ctx -> context
    - src -> source（惯例情况除外）
    - cmd -> command
    - sb（尤其禁用这个！） -> builder
- **强制大小写规范**（以下全大写的在特定情况下也可使用全小写）
    - FFmpeg / ffmpeg
    - MP4Box / mp4box
    - Aria2c / aria2c
    - ID
    - Url
    - AV、BV、SS、EP、MD
    - Xml、Xaml、Json
    - TV
    - PGC / UGC
    - AVC / HEVC / AV1 / AAC / FLAC / Dolby
    - FLV / MP4 / MP3 / M4A
    - PCDN

## 程序设计

- 命令行选项
    - 名称不要过长，Description 要充分换行
    - 输入格式
        - 涉及音视频的：`<ID><value>`（如 opusXXXXXX、BVXXXXXX）或直接 url

### Stub 归属

`BBDown.Core.Tests/Stubs/` 是测试替身的唯一来源，属「一个测试代码文件最多对应一个项目代码文件」的已确认例外：这些文件不对应任何项目代码文件。测试文件内**不再** private 复制 `HttpMessageHandler` / `HttpContent` / 临时目录 / 脚本序列，一律调用 `Stubs` 下已有的类型

- `Stubs/HttpStub.cs` 是替换进程级静态 `HTTPUtil.AppHttpClient` 的**唯一**入口，用例不得直接改这个静态
- 替换其它静态的测试用各自独立的集合定义，并在注释中写明换的是哪个静态
- 确有独占语义、无人复用的桩（如 `ResumeDownloadTests` 的 Range / 并发峰值桩）可留在测试文件内保持 `private`，但须在注释中说明独占理由

**序列化约定**：xUnit 不会因漏挂 `[Collection]` 报错，漏挂只表现为偶发失败。凡替换进程级静态的测试类必须挂对应的 `[CollectionDefinition]`，且**必须用类型形式** `[Collection<XxxDefinition>]`；字符串形式 `[Collection("名字")]` 在没有同名 `[CollectionDefinition("名字")]` 时会静默另开一个可并行的集合，串行保护完全失效

## WPF 要求

- 注意：本节针对已废弃的 WPF 实现；`BBDown.GUI` 已迁移至 Avalonia（`.axaml`），以下规则不再适用，请勿套用

- 开发 WPF 遵守以下要求，与其他冲突以此为准

- 界面设计
    - 灵活性
        - 不同的系统字体大小
        - 窗口任意伸缩
            - 可设最小 `Height`/`Width`
    - `Margin` 从大到小：`20 -> 15 -> 10 -> 5 -> 3`
    - 布局`Panel`
        - 明确表格/表单（或实质类似）场景：`Grid`
        - 其余场景：`StackPanel`/`WrapPanel`/`DockPanel`
            - 尤其善用 `DockPanel`
        - 不建议写死任何 `Height`/`Width`，特殊情况可以（窗口整体、大的布局面板）
            - 图标场景除外
        - 窗口最外层布局 `Panel` 至少 `Margin="10"`
        - `Grid`
            - 不能写死 `ColumnDefintion` 和 `RowDefintion` 的绝对大小
        - `ZIndex`：可选取值 `1/2/4/8/16/32/64/128/256...`
    - `Button`
        - 推荐默认值`Padding="15,3"`，按需覆盖
- 控件命名
    - UpperCamelCase
    - `TextBlock` 以 `Text` 为后缀
    - `ListBox`/`ListView` 以 `List` 为后缀
    - `XxxxButton` 以 `Button` 为后缀
    - 其余 `XxxxBox` 以 `Box` 为后缀
    - 其余以控件名为后缀
- 事件处理程序
    - UpperCamelCase
    - `<控件名><事件名>`，中间无下划线
    - `(object o, XxxxEventArgs e)`
    - 处理逻辑相近的，可以公用事件处理程序
        - 起手式：

            ```csharp
            if (o is not <Control> <control>)
            {
                return;
            }

            <control>...
            ```

        - 可以使用 `Tag` 来区分/标记
- 文件布局
    1. 私有字段
    2. 公开字段/属性
    3. 构造函数
    4. 事件处理程序
    5. 其他方法
- 外部使用
    - 永远不要 `using System.Windows.Forms`
    - 永远不要为 WPF 程序创建任何测试
    - 选择文件夹请使用 `ookii-dialogs-wpf` 中的 `VistaFolderBrowserDialog`
    - `MessageBox` 请使用 `ookii-dialogs-wpf` 中的 `TaskDialog`
    - `ookii-dialogs-wpf` 最新版本是 `v5.0.1`
- 杂项
    - 使用 `nullable`
    - 永远要注册 `Application.DispatcherUnhandledException` 兜住所有异常
    - 所有窗体类都应为 `public`
    - 单独分出 `UserControl` 要经过我确认
    - 应用程序全局变量放在 `App` 下的 `static` (`readonly` 可选) 属性
    - 充分使用 `VirtualizingStackPanel`
    - 避免过深视觉树
    - 样式具有大量重复的，在 `Theme.xaml` 新建 `Style`
        - 在 `App.xaml` 的 `MergedDictionary` 中包含 `Theme.xaml`

## 工作

你总会遇到另一个 AGENT 在仓库里面同时工作，永远不要破坏别人的工作！

### Git 与 worktree

- `Plugins`
    - 除了 `BBDown.Sample` 以外，每一个插件都是一个单独的 git 仓库，且被 `.gitignore` 忽略
    - 仓库的远程指向 `origin/plugins/<name>`，本地分支名称为 `plugins/<name>`
    - `Plugins` 下面所有仓库与主仓库都指向同样的 github 远程，但是是不同分支
    - 所有插件构建配置完全独立（自带 `Directory.Build.props` / `Directory.Packages.props` / `global.json`

**永远不要使用 `git -C`，先 `cd` 再 `commit`！**

### 代码审查

在审查代码时，你尤其应该注意：

- HACK - 特判逻辑、不当的短路逻辑、破窗行为、不当的隐式 (implict) 行为
- 函数职责 - 禁止转发函数，函数外包装是否应该内置，返回值设计
- 异步 - 多余等待、缺少等待
- 检查代码 - 检查过晚，检查在嵌套中过深等

根本：维护代码的长期质量，在保持性能基线的情况保持极高的可维护性、可扩展性（但不要过度 OOP）

## 其他内容

AGENT 对此文档的修改只能添加在本节，在本节添加内容无需经过批准

其他节不许动。我会定期从中选取移动到上面

此处应做为添加**约定**的最高优先级。超越 `MEMORY.md` 和工作日志

### 判别联合特例

`BBDown.Core/ResourceId.cs` 采用嵌套 `record`实现判别联合，属「禁止嵌套类」规则的已确认例外

直播录制走独立链路（`LiveInputResolver` → `LiveDownload`），不经 `ResourceId`，故无对应子类型

### FLV 交互选清晰度不生效（故意设计）

`FlvDownload` 交互式清晰度选择（`PickDfn` → 按所选 dfn 重解析）对最终产物**没有影响**：`Parser` 对 WEB 通道一律按 `Config.MaxQn` 请求，FLV 强制最高清晰度，所选 dfn 不会改变下载的分片。该行为是既定设计，**不要**“修复”成让所选 dfn 真正生效。`Parser.ExtractTracksAsync` 的 `qn` 参数对 WEB 通道被刻意忽略（INTL 通道除外），改 `Parser` 时须保持这一点

### 进程级静态检查单

新增任何进程级静态（static 可变字段 / 属性槽位）前必须回答：**serve 并发下谁会同时写它**。按语义对号入座三种标准形态：

- 任务级配置 → 不可变快照逐层透传（参照 `ToolPaths` / `AppConfig` / `RunConfig`）
- 上下文作用域 → AsyncLocal 作用域句柄（参照 `MessageBus.BeginScope`）
- 跨宿主注册表 → 按会话键控的 `ConcurrentDictionary` + 原子摘除（参照 `LiveSignal`）

只读缓存与宿主固有单例（如 CLI 控制台钩子）可保留进程级，但须在注释中声明写者与写入时机

### 构建与测试只在收尾时跑一次

**铁律**：一轮修复中途**禁止**执行 `dotnet build` / `dotnet test` / `vue-tsc` / `vitest`

- 逐处构建把一次批量改动拆成数十次全量编译，耗时远超收益，且中途的红多是半成品状态造成的噪声
- 中途构建通过**不构成**任何保证：后续改动照样可能把它打破
- 例外只有一种：改动确实无法靠阅读排错，必须先确认能否编译才能继续写（例如新增的公开成员名已被别处引用）。除此之外一律先改完
- 收尾时统一跑：`dotnet build BBDown.slnx -c Debug -t:Compile`（须 0 警告 0 错误）、`dotnet test BBDown.slnx -c Debug`、`vue-tsc --build --force`、`vitest run`
- 收尾发现红时**不要**回到「改一处验一处」的节奏；把整批改完再统一重跑

### tsgolint 在本机不可用

`.oxlintrc.jsonc` 的 `options` 节（`typeAware` / `typeCheck`）使 oxlint spawn `tsgolint.CMD`，本机该 spawn 必败（os error 231，所有的管道范例都在使用中），oxlint 随即整体退出、无诊断输出。`tsgolint.CMD` 经 cmd.exe 手动调用正常，属 oxlint 自身拒绝 spawn `.CMD`，与 shim 和配置无关。跑 BBDown.WebUI 的 lint 时用 `-c` 指向去掉 `options` 节的配置副本（放临时目录，勿入仓库），改动只要求不新增诊断
