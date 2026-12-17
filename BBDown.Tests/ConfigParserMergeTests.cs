using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;

namespace BBDown.Tests;

public sealed class ConfigParserMergeTests : IDisposable
{
    private const string SampleUrl = "https://www.bilibili.com/video/BV133411X769/";

    private readonly string configPath = Path.Combine(Path.GetTempPath( ), $"BBDown.{Guid.NewGuid( ):N}.config");

    public void Dispose( )
    {
        if (File.Exists(configPath))
        {
            File.Delete(configPath);
        }
    }

    private DownloadRequest Merge(string configContent, params string[] cliArgs)
    {
        File.WriteAllText(configPath, configContent);
        string[] args = [.. cliArgs, "--config", configPath];

        DownloadRequest? captured = null;
        var root = CommandLineInvoker.GetRootCommand(o =>
        {
            captured = o;
            return Task.FromResult(0);
        });

        var merged = ConfigParser.MergeWithConfig(args, root.Parse(args));
        Assert.Equal(configPath, merged.Path);
        Assert.False(merged.ReadFailed);
        Assert.Empty(merged.Result.Errors);
        merged.Result.Invoke( );

        Assert.NotNull(captured);
        return captured!;
    }

    [Fact]
    public void Config_SuppliesOptionMissingFromCommandLine( )
    {
        var opt = Merge("-g avd\n--work-dir \"D:/videos\"\n", SampleUrl);
        Assert.True(opt.Content.Has(DownloadContent.Danmaku));
        Assert.Equal("D:/videos", opt.WorkDir);
    }

    [Fact]
    public void CommandLine_WinsOverConfig( )
    {
        var opt = Merge("--work-dir \"D:/from-config\"\n", SampleUrl, "--work-dir", "D:/from-cli");
        Assert.Equal("D:/from-cli", opt.WorkDir);
    }

    // string[] 选项：命令行显式给过 --get 则配置里的 --get 被跳过，不会重复累积
    [Fact]
    public void Config_GetSkippedWhenCommandLineExplicit( )
    {
        var opt = Merge("-g d\n", SampleUrl, "-g", "av");
        Assert.Equal(DownloadContent.Audio | DownloadContent.Video, opt.Content);
    }

    [Fact]
    public void Config_CanAddAiSubtitle( )
    {
        var opt = Merge("-w S\n", SampleUrl);
        Assert.True(opt.Content.Has(DownloadContent.AiSubtitle));
    }

    // 同一数组选项在配置里写多行：重放时每个值各带一次选项名，第二个值不能变成未匹配 token
    [Fact]
    public void Config_RepeatedArrayOption_KeepsEveryValue( )
    {
        var opt = Merge("-W s\n-W S\n", SampleUrl);
        Assert.False(opt.Content.Has(DownloadContent.Subtitle));
        Assert.False(opt.Content.Has(DownloadContent.AiSubtitle));
        Assert.True(opt.Content.Has(DownloadContent.Video));
    }

    [Fact]
    public void Config_IgnoresCommentsAndBlankLines( )
    {
        var opt = Merge("# 这是注释\n\n-g avd\n", SampleUrl);
        Assert.True(opt.Content.Has(DownloadContent.Danmaku));
    }

    [Fact]
    public void Config_SuppliesUrlWhenCommandLineHasNone( )
    {
        var opt = Merge($"{SampleUrl}\n-g avd\n");
        Assert.Equal(SampleUrl, opt.Url);
        Assert.True(opt.Content.Has(DownloadContent.Danmaku));
    }

    [Fact]
    public void Merge_ConfigSelectsSubcommand_DoesNotSupplyRootUrl( )
    {
        var root = CommandLineInvoker.GetRootCommand(_ => Task.FromResult(0));
        var merged = ConfigParser.Merge([], root.Parse(""), root.Parse([SampleUrl, "serve"]), configPath);
        Assert.NotEmpty(merged.Result.Errors);
        Assert.Empty(merged.Result.Tokens);
    }

    [Fact]
    public void CommandLineUrl_WinsOverConfigUrl( )
    {
        var opt = Merge("https://www.bilibili.com/video/BV1from2config\n", SampleUrl);
        Assert.Equal(SampleUrl, opt.Url);
    }

    [Theory]
    [InlineData(SampleUrl, true)]
    [InlineData($"{SampleUrl} --utf8-output false", false)]
    public void Merge_Download_AppliesConfigUnlessOverridden(string commandLine, bool expected)
    {
        var root = CommandLineInvoker.GetRootCommand(_ => Task.FromResult(0));
        var args = commandLine.Split(' ');
        var merged = ConfigParser.Merge(args, root.Parse(args), root.Parse("-e hevc --utf8-output"), configPath);
        Assert.Empty(merged.Result.Errors);
        Assert.Equal("hevc", merged.Result.GetValue(CliOptions.EncodingPriority));
        Assert.Equal(expected, merged.Result.GetValue(CliOptions.Utf8Output));
    }

    [Theory]
    [InlineData("--version", true)]
    [InlineData("--help", true)]
    [InlineData("--help --utf8-output false", false)]
    public void Merge_TerminatingOption_PreservesCommandAndOutputDefaults(string commandLine, bool expected)
    {
        var root = CommandLineInvoker.GetRootCommand(_ => Task.FromResult(0));
        var args = commandLine.Split(' ');
        var config = root.Parse([SampleUrl, "-e", "hevc", "--utf8-output"]);
        var merged = ConfigParser.Merge(args, root.Parse(args), config, configPath);
        Assert.Empty(merged.Result.Errors);
        Assert.Equal(args, merged.Result.Tokens.Select(t => t.Value));
        Assert.Equal(expected, merged.GetOption(CliOptions.Utf8Output)?.GetValueOrDefault<bool>( ));
    }

    [Fact]
    public void Merge_VersionWithExplicitOption_PreservesError( )
    {
        var root = CommandLineInvoker.GetRootCommand(_ => Task.FromResult(0));
        string[] args = ["--version", "-e", "hevc"];
        var merged = ConfigParser.Merge(args, root.Parse(args), root.Parse("--utf8-output"), configPath);
        Assert.NotEmpty(merged.Result.Errors);
    }

    [Fact]
    public void MergeWithConfig_MissingFile_ReturnsOriginalResult( )
    {
        string[] args = [SampleUrl, "--config", Path.Combine(Path.GetTempPath( ), "definitely-not-here.config")];
        var root = CommandLineInvoker.GetRootCommand(_ => Task.FromResult(0));
        var cli = root.Parse(args);
        var merged = ConfigParser.MergeWithConfig(args, cli);
        Assert.Null(merged.Path);
        Assert.False(merged.ReadFailed);
        Assert.Same(cli, merged.Result);
    }

    [Fact]
    public void MergeWithConfig_EmptyFile_ReturnsOriginalResult( )
    {
        File.WriteAllText(configPath, "# 只有注释\n\n");
        string[] args = [SampleUrl, "--config", configPath];
        var root = CommandLineInvoker.GetRootCommand(_ => Task.FromResult(0));
        var cli = root.Parse(args);
        var merged = ConfigParser.MergeWithConfig(args, cli);
        Assert.Equal(configPath, merged.Path);
        Assert.False(merged.ReadFailed);
        Assert.Same(cli, merged.Result);
    }
}
