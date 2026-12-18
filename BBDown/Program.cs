using System;
using System.CommandLine;
using System.Linq;
using System.Threading.Tasks;

using BBDown.Cli;
using BBDown.Core;
using BBDown.Core.Download;
using BBDown.Core.Live;
using BBDown.Core.Logging;
using BBDown.Core.Pipeline;
using BBDown.Core.Util;

using static BBDown.Core.Logger;

namespace BBDown;

internal sealed class Program
{
    private static void OnCancelKeyPress(object? sender, ConsoleCancelEventArgs e)
    {
        e.Cancel = true;

        // Ctrl+Break（SIGQUIT）在录制直播时是「停录并混流」，绝不能触发全局取消——那会把随后的 ffmpeg 一起杀掉
        // 非录制场景 LiveSignal 里没有会话，TryRequestStopAny 固定为 false，直接落回原有的全局取消路径
        if (e.SpecialKey == ConsoleSpecialKey.ControlBreak && LiveSignal.TryRequestStopAny( ))
        {
            // 与全部控制台写入同锁：换行会插进进度条帧中间
            lock (ConsoleHost.WriteGate)
            {
                if (!Console.IsOutputRedirected)
                {
                    Console.WriteLine( );
                }
            }

            LogWarn("收到停止信号，正在结束录制并混流...");
            return;
        }

        // 这样“正在退出”不会被残留的渲染定时器冲掉；随后换行再打印提示
        AppEnv.Cancel( );
        try
        {
            lock (ConsoleHost.WriteGate)
            {
                if (!Console.IsOutputRedirected)
                {
                    Console.WriteLine( );
                }

                Console.ResetColor( );
                Console.CursorVisible = true;
            }

            if (!OperatingSystem.IsWindows( ))
            {
                System.Diagnostics.Process.Start("stty", "echo");
            }
        }
        catch { }

        LogWarn("收到取消信号，正在退出...");
    }

    public static async Task<int> Main(string[] args)
    {
        args = NormalizeArguments(args);
        var rootCommand = CommandLineInvoker.GetRootCommand(RunApp);
        rootCommand.Description = "BBDown 是一个哔哩哔哩视频下载 / 解析命令行工具。";
        // 关闭未匹配 token 报错：配置文件补齐依赖重新解析整段参数表，且 url 位置参数
        // 的宽容匹配（任意串）由根命令声明；强校验交给 TryReportParseErrors 的显式错误路径
        rootCommand.TreatUnmatchedTokensAsErrors = false;

        var parserConfiguration = new ParserConfiguration( )
        {
            // 短选项不捆绑：-ab 必须按「名为 ab 的未知选项」报错，而不是拆成 -a -b
            EnablePosixBundling = false,
        };

        var cliResult = rootCommand.Parse(args, parserConfiguration);
        var isRoot = cliResult.CommandResult.Command == rootCommand;
        var config = isRoot
            ? ConfigParser.MergeWithConfig(args, cliResult)
            : new ConfigMerge(cliResult);
        var rootResult = config.Result;

        ConsoleOutput.Configure(ResolveUtf8Output(config));
        Console.CancelKeyPress += OnCancelKeyPress;
        using var messageRenderer = new ConsoleMessageRenderer( );

        Console.BackgroundColor = ConsoleColor.DarkBlue;
        Console.ForegroundColor = ConsoleColor.White;
        var ver = System.Reflection.Assembly.GetExecutingAssembly( ).GetName( ).Version!;
        Console.Write($"BBDown Next v{ver.Major}.{ver.Minor}.{ver.Build}");
        Console.ResetColor( );
        Console.WriteLine( );
        Console.WriteLine( );

        if (config.Path is not null)
        {
            Log($"加载配置文件：{config.Path}");
        }

        if (config.ReadFailed)
        {
            LogError("配置文件读取异常，忽略");
        }

        if (isRoot && rootResult.Errors.Count > 0 && rootResult.GetResult(CliOptions.Url) is not { Tokens.Count: > 0 })
        {
            PrintUsageExample( );
        }

        if (!TryReportParseErrors(rootResult))
        {
            return 1;
        }

        // TreatUnmatchedTokensAsErrors 保持关闭（配置文件补齐依赖宽容解析），未匹配 token（敲错的短选项等）
        // 落在 UnmatchedTokens，须在进入执行前拦截：放行只会落进输入解析抛出含糊的「输入有误」
        if (rootResult.UnmatchedTokens is { Count: > 0 } unmatched)
        {
            Console.ForegroundColor = ConsoleColor.Red;
            Console.Error.WriteLine($"未识别的参数：{string.Join(" ", unmatched)}");
            Console.ResetColor( );
            // 内容字符一次只能带一个值：-W s S 的第二个值会落到这里，报错后直接给出可用写法
            if (unmatched.All(ContentSelector.IsContentOnly))
            {
                Console.Error.WriteLine("内容字符需连写（如 -g av、-W sS）或重复选项（如 -W s -W S）");
            }

            Console.Error.WriteLine("请使用 BBDown --help 查看帮助");
            return 1;
        }

        return await rootResult.InvokeAsync(new InvocationConfiguration( ) { EnableDefaultExceptionHandler = true });
    }

    internal static bool ResolveUtf8Output(ConfigMerge config)
    {
        var option = config.GetOption(CliOptions.Utf8Output);
        return option switch
        {
            // --help 跳过参数校验，但重复赋值仍会使取值抛出异常
            { Tokens.Count: > 1 } => false,
            { Implicit: false } => option.GetValueOrDefault<bool>( ),
            _ => config.Result.CommandResult.Command.Name == SubCommands.ServeName
                && ServeEnvironment.ReadBool(CliOptions.Utf8Output.Name) is true
        };
    }

    internal static string[] NormalizeArguments(string[] args)
    {
        return [.. args.Select(value => value.Trim('\r', '\n', '\t').Trim( ))];
    }

    private static bool TryReportParseErrors(ParseResult parseResult)
    {
        if (parseResult.Errors.Count == 0)
        {
            return true;
        }

        Console.ForegroundColor = ConsoleColor.Red;
        Console.Error.WriteLine(parseResult.Errors[0].Message);
        Console.ResetColor( );
        Console.Error.WriteLine("请使用 BBDown --help 查看帮助");
        return false;
    }

    private static void PrintUsageExample( )
    {
        Console.WriteLine("""
        BBDown 哔哩哔哩下载器

        用法示例：
          BBDown <视频地址>                下载视频（支持 AV / BV / EP / SS）
          BBDown <视频地址> -p 1-5         仅下载第 1~5 集
          BBDown <视频地址> -g a           仅下载音频
          BBDown <视频地址> -g av -W s     不下载字幕
          BBDown <专栏地址|cv 号>          导出专栏为 Markdown
          BBDown login                     登录账号（加 --tv 登录 TV，加 --app 登录 APP）
          BBDown serve                     以服务器模式运行
          BBDown --help                    查看全部参数说明

        """);
    }

    private static async Task<int> RunApp(DownloadRequest myOption)
    {
        // 无参数运行（url 为空）时给出用法示例即退出：放行只会落进输入解析抛「输入有误」
        // --help / --version 由 InvokeAsync 在进入动作前处理，不会到达此处
        if (string.IsNullOrWhiteSpace(myOption.Url))
        {
            PrintUsageExample( );
            return 1;
        }

        // b23.tv 短链需展开后再识别形式：独立链路（直播 / 专栏 / 集合）展开到对应 URL 才能正确分流
        // （否则落入通用解析抛"未知 id 类型"）。重复展开无副作用，下游 OpusDownload 二次展开无副作用
        var url = myOption.Url;
        if (url.Contains("b23.tv", StringComparison.OrdinalIgnoreCase))
        {
            url = await HTTPUtil.GetWebLocationAsync(url, AppEnv.CancellationToken);
            myOption = myOption with { Url = url };
        }

        // 进程级全局状态只在每次 CLI 运行起点设置一次（serve 模式不在此路径
        // ServeRequestOptions 已剔除 Debug/UserAgent，故 serve 任务不触碰这些全局，避免并发互相踩踏）
        Config.SetDebugLog(myOption.Debug);
        // UA 不在此设置：WorkSetup.ResolveConfig 已把 myOption.UserAgent 落入请求级 AppConfig
        // GUI 等并发宿主按任务各自生效，不经进程级全局

        Log($"任务开始时间：{DateTime.Now:yyyy-MM-dd HH:mm:ss}");
        try
        {
            // 交互消费端先于一切装配：独立链路的空间动态会复用视频管道（-iap / -iaq 提问需有应答端）
            // 视频管道的解析期（逐集确认）同样可能触发；进度条钩子由 CliInteraction 静态属性保存
            using var interaction = new CliInteraction( );

            // 独立链路（直播 / 专栏 / 文集 / 空间图文 / 音频 / 空间动态）：输入形式识别为纯字符串逻辑（TryDispatch）
            // 不构造 WorkContext 也就不会因为缺少 ffmpeg 而失败；执行统一经 WorkerDispatcher 分发
            if (InputResolver.TryDispatch(myOption.Url, out var dispatchId))
            {
                foreach (var debug in ContentSelector.DescribeInactive(myOption.Content, ContentSelector.ModeOf(dispatchId)))
                {
                    LogDebug(debug);
                }

                if (dispatchId is ResourceId.LiveRoom)
                {
                    // 直播录制产物是无限增长的流，分 P 选择、清晰度优先级那套解析对它无意义
                    try
                    {
                        using var liveProgress = new LiveProgress( );
                        await WorkerDispatcher.RunAsync(dispatchId, myOption, default, null, AppEnv.CancellationToken);
                        return 0;
                    }
                    catch (OperationCanceledException) when (AppEnv.CancellationToken.IsCancellationRequested)
                    {
                        LogWarn("录制已中断，已录制的分段文件保留在工作目录中（未混流）。");
                        return 130;
                    }
                }

                // 图片 / 音频可能上百条，进度条比逐条日志更直观（按条数上报 ProgressBus 样本）
                using var itemProgressBar = new ProgressBar(AppEnv.CancellationToken);
                await WorkerDispatcher.RunAsync(dispatchId, myOption, default, null, AppEnv.CancellationToken);
                return 0;
            }

            using var progressBar = new ProgressBar(AppEnv.CancellationToken);
            await DownloadPipeline.RunAsync(myOption, ct: AppEnv.CancellationToken);
            return 0;
        }
        catch (Exception e)
        {
            return MapExitCode(e);
        }
    }

    // RunApp 的异常→退出码映射收成纯函数，便于独立验证；RunApp 只保留业务编排
    private static int MapExitCode(Exception e)
    {
        if (e is OperationCanceledException && AppEnv.CancellationToken.IsCancellationRequested)
        {
            LogWarn("下载已取消。已下载的部分会保留在临时文件中，重新运行命令可断点续传。");
            return 130;
        }

        // 工作目录问题是用户侧输入错误，只打印清晰文案，不带「请升级」误导语（退出码 1）
        if (e is WorkDirException)
        {
            LogError(e.Message);
            return 1;
        }

        if (IsChargedPreviewOnly(e))
        {
            LogWarn("全部所选分 P 均为充电专属试看片段，未产出文件（退出码 2）");
            return 2;
        }

        string msg;
        if (Config.DebugLog)
        {
            msg = e.ToString( );
        }
        else
        {
            // 非 DebugLog 下展开内层异常，否则多分 P 失败只显示一行无信息文案
            // 有界展开，避免数万分 P 全失败时拼接成 MB 级单条消息
            msg = $"\n{Utils.FormatErrorMessage(e)}";
        }

        Console.BackgroundColor = ConsoleColor.Red;
        Console.ForegroundColor = ConsoleColor.White;
        Console.Write(msg);
        Console.ResetColor( );
        Console.WriteLine( );
        Console.WriteLine( );
        return 1;
    }

    // 混合场景（部分充电试看 + 部分真实失败）返回 false 走退出码 1
    // 让 exit == 2 成为强断言：没有任何分 P 因真实故障失败，唯一原因是充电权限
    internal static bool IsChargedPreviewOnly(Exception e)
    {
        return e is ChargedPreviewException
               || (e is AggregateException agg && agg.InnerExceptions.Count > 0
                   && agg.InnerExceptions.All(inner => inner is ChargedPreviewException));
    }
}
