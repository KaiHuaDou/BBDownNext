using System;
using System.CommandLine;
using System.CommandLine.Parsing;
using System.Globalization;

namespace BBDown.Cli;

/// <summary>
/// serve 选项的环境变量回退：选项名去掉前导 --、连字符换下划线并转大写后加 BBDOWN_ 前缀
/// 命令行显式给出时以命令行为准
/// </summary>
internal static class ServeEnvironment
{
    /// <summary>
    /// 读取字符串选项：命令行非空值优先，其次环境变量，最后原值
    /// </summary>
    public static string? String(ParseResult result, string optionName)
    {
        var cliValue = result.GetValue<string>(optionName);
        if (!string.IsNullOrEmpty(cliValue))
        {
            return cliValue;
        }

        var envValue = Environment.GetEnvironmentVariable(EnvName(optionName));
        return string.IsNullOrEmpty(envValue) ? cliValue : envValue;
    }

    /// <summary>
    /// 读取整数选项：命令行显式给出优先，其次环境变量，非法环境变量回落默认值
    /// </summary>
    public static int Int(ParseResult result, string optionName)
    {
        if (IsExplicit(result, optionName))
        {
            return result.GetValue<int>(optionName);
        }

        var envValue = Environment.GetEnvironmentVariable(EnvName(optionName));
        return int.TryParse(envValue, NumberStyles.Integer, CultureInfo.InvariantCulture, out var value)
            ? value
            : result.GetValue<int>(optionName);
    }

    /// <summary>
    /// 读取布尔选项：命令行显式给出优先，其次环境变量（true / false，忽略大小写），其余回落默认值
    /// </summary>
    public static bool Bool(ParseResult result, string optionName)
    {
        if (!IsExplicit(result, optionName) && ReadBool(optionName) is { } value)
        {
            return value;
        }

        return result.GetValue<bool>(optionName);
    }

    /// <summary>
    /// 读取选项对应的布尔环境变量，未设置或非 true / false 时为 null
    /// </summary>
    public static bool? ReadBool(string optionName)
    {
        var envValue = Environment.GetEnvironmentVariable(EnvName(optionName));
        return bool.TryParse(envValue, out var value) ? value : null;
    }

    private static bool IsExplicit(ParseResult result, string optionName)
    {
        return result.GetResult(optionName) is OptionResult { Implicit: false };
    }

    private static string EnvName(string optionName)
    {
        return $"BBDOWN_{optionName.TrimStart('-').Replace('-', '_').ToUpperInvariant()}";
    }
}
