using System;
using System.Collections.Generic;
using System.CommandLine;
using System.CommandLine.Parsing;
using System.IO;
using System.Linq;

using BBDown.Core;

namespace BBDown.Cli;

internal readonly record struct ConfigMerge(ParseResult Result, string? Path = null, ParseResult? Defaults = null, bool ReadFailed = false)
{
    public OptionResult? GetOption(Option option)
    {
        var result = Result.GetResult(option);
        return result is { Implicit: false } ? result : Defaults?.GetResult(option) ?? result;
    }
}

internal static class ConfigParser
{
    public static ConfigMerge MergeWithConfig(string[] cliArgs, ParseResult cliResult)
    {
        ArgumentNullException.ThrowIfNull(cliResult);
        string? configPath = null;
        ParseResult configResult;
        try
        {
            configPath = cliResult.GetValue<string>(CliOptions.ConfigFile.Name);
            if (string.IsNullOrEmpty(configPath))
            {
                configPath = Path.Combine(AppEnv.AppDir, "BBDown.config");
            }

            if (!File.Exists(configPath))
            {
                return new ConfigMerge(cliResult);
            }

            configResult = cliResult.RootCommandResult.Command.Parse(TokenizeConfigLines(configPath));
        }
        catch (Exception)
        {
            return new ConfigMerge(cliResult, configPath, ReadFailed: true);
        }

        return Merge(cliArgs, cliResult, configResult, configPath);
    }

    internal static ConfigMerge Merge(string[] cliArgs, ParseResult cliResult, ParseResult configResult, string configPath)
    {
        // 终止型选项接管命令时，配置文件只提供默认值，追加参数会触发 --version 的互斥检查
        if (cliResult.CommandResult.Children.OfType<OptionResult>( ).Any(o => !o.Implicit && o.Option.Action is { Terminating: true }))
        {
            return new ConfigMerge(cliResult, configPath, configResult);
        }

        // URL 须排在最前，避免被开关型选项吞掉
        List<string>? args = null;
        if (configResult.CommandResult == configResult.RootCommandResult
            && cliResult.GetResult(CliOptions.Url) is not { Tokens.Count: > 0 }
            && configResult.GetResult(CliOptions.Url) is { Tokens: [var url] })
        {
            args = [url.Value, .. cliArgs];
        }

        foreach (var o in configResult.CommandResult.Children.OfType<OptionResult>( ))
        {
            // 单值选项重复时 System.CommandLine 会在取值时抛出异常
            if (o.Implicit || cliResult.GetResult(o.Option) is { Implicit: false })
            {
                continue;
            }

            args ??= [.. cliArgs];
            if (o.Tokens.Count == 0)
            {
                args.Add(o.Option.Name);
                continue;
            }

            // 数组选项默认每次只接收一个值
            foreach (var token in o.Tokens)
            {
                args.Add(o.Option.Name);
                args.Add(token.Value);
            }
        }

        var result = args is null
            ? cliResult
            : cliResult.RootCommandResult.Command.Parse(args, cliResult.Configuration);
        return new ConfigMerge(result, configPath);
    }

    // 配置行 → argv token 的纯函数：跳过空行与 # 注释；带空格的 `-x y` 拆成两项并去引号
    // 不带空格的 `-x` / 整行被引号包住的情况原样去引号返回
    internal static string[] TokenizeConfigLines(string configPath)
    {
        return
        [
            .. File.ReadAllLines(configPath)
                .Where(s => !string.IsNullOrWhiteSpace(s) && !s.TrimStart( ).StartsWith('#'))
                .SelectMany(SplitConfigLine)
                .Select(x => x.Trim('"'))
        ];
    }

    // 空格位置只扫一次：Contains 与 IndexOf 各扫一遍是同一件事
    // 值段 Trim 吞掉连续空格：选项与值之间写多空格时值不得带前导空白
    private static string[] SplitConfigLine(string raw)
    {
        var line = raw.Trim( );
        var spaceIndex = line.IndexOf(' ');
        if (!line.StartsWith('-') || spaceIndex < 0)
        {
            return [line];
        }

        return [line[..spaceIndex], line[(spaceIndex + 1)..].Trim( )];
    }
}
