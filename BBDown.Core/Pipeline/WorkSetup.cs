using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.Json;

using BBDown.Core.Auth;
using BBDown.Core.Download;

using static BBDown.Core.Logger;
using static BBDown.Core.Util.Utils;

namespace BBDown.Core.Pipeline;

/// <summary>
/// 运行前装配：工具路径、工作目录与优先级
/// </summary>
public static class WorkSetup
{
    /// <summary>
    /// 由请求生成运行配置
    /// </summary>
    /// <param name="myOption">下载请求</param>
    public static RunConfig Build(DownloadRequest myOption)
    {
        // 解析外部工具路径（不可变快照，作为 ToolPaths 向下透传，不写进程级静态）
        var tools = ResolveToolPaths(myOption);

        // 确定当前任务的工作目录（不修改进程全局 CurrentDirectory，serve 模式下多任务会互相踩踏）
        var workDir = ResolveWorkDir(myOption);

        // 解析优先级
        var (encodingPriority, firstEncoding) = ParseEncodingPriority(myOption);
        var dfnPriority = ParseDfnPriority(myOption);
        var audioDfnPriority = ParsePriorityList(myOption.AudioQuality);

        var downloadDanmakuFormats = ParseDownloadDanmakuFormats(myOption);

        var commentCount = Math.Max(0, myOption.CommentCount);
        var commentSortHot = !string.Equals(myOption.CommentSort, "time", StringComparison.OrdinalIgnoreCase);
        var commentFormats = ParseCommentFormats(myOption);

        var lang = myOption.Lang;
        var delay = myOption.DelayPerPage;

        LogDebug("AppDirectory: {0}", AppEnv.AppDir);
        LogDebug("运行参数：{0}", JsonSerializer.Serialize(myOption.WithSecretsRedacted( ), DownloadRequestJsonContext.Default.DownloadRequest));
        return new RunConfig(
            EncodingPriority: encodingPriority,
            DfnPriority: dfnPriority,
            AudioDfnPriority: audioDfnPriority,
            FirstEncoding: firstEncoding,
            EncodingFirst: myOption.EncodingFirst,
            Content: myOption.Content,
            Mux: myOption.Mux,
            DownloadDanmakuFormats: downloadDanmakuFormats,
            CommentCount: commentCount,
            CommentSortHot: commentSortHot,
            CommentFormats: commentFormats,
            Input: myOption.Url,
            Lang: lang,
            Delay: delay,
            Tools: tools,
            WorkDir: workDir);
    }

    /// <summary>
    /// 解析用户指定的编码优先级，返回优先级表与首个编码
    /// </summary>
    internal static (Dictionary<string, byte> EncodingPriority, string FirstEncoding) ParseEncodingPriority(DownloadRequest myOption)
    {
        var encodingPriority = new Dictionary<string, byte>( );
        var firstEncoding = "";
        if (myOption.EncodingPriority != null)
        {
            var encodingPriorityTemp = myOption.EncodingPriority
                .ToUpperInvariant( )
                .Replace('，', ',')
                .Replace("-", string.Empty)
                .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                .Where(s => !string.IsNullOrEmpty(s)).ToList( );
            byte index = 0;
            firstEncoding = encodingPriorityTemp.FirstOrDefault( ) ?? "";
            foreach (var encoding in encodingPriorityTemp)
            {
                if (encodingPriority.ContainsKey(encoding))
                {
                    continue;
                }

                encodingPriority[encoding] = index;
                index++;
            }
        }

        return (encodingPriority, firstEncoding);
    }

    internal static DanmakuFormat[] ParseDownloadDanmakuFormats(DownloadRequest myOption)
    {
        if (string.IsNullOrEmpty(myOption.DownloadDanmakuFormats))
        {
            return DanmakuFormatInfo.DefaultFormats;
        }

        var formats = myOption.DownloadDanmakuFormats.Replace("，", ",").ToLower( ).Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries);
        if (formats.Any(format => !DanmakuFormatInfo.AllFormatNames.Contains(format)))
        {
            LogError($"包含不支持的下载弹幕格式：{myOption.DownloadDanmakuFormats}。");
            return DanmakuFormatInfo.DefaultFormats;
        }

        return [.. formats.Select(DanmakuFormatInfo.FromFormatName)];
    }

    internal static CommentFormat[] ParseCommentFormats(DownloadRequest myOption)
    {
        if (string.IsNullOrEmpty(myOption.CommentFormats))
        {
            return CommentFormatInfo.DefaultFormats;
        }

        var formats = myOption.CommentFormats.Replace("，", ",").ToLower( ).Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries);
        if (formats.Any(format => !CommentFormatInfo.AllFormatNames.Contains(format)))
        {
            LogError($"包含不支持的评论导出格式：{myOption.CommentFormats}。");
            return CommentFormatInfo.DefaultFormats;
        }

        // 去重：同一格式写两遍只会让后一次覆盖前一次，白跑一趟 IO
        return [.. formats.Select(CommentFormatInfo.FromFormatName).Distinct( )];
    }

    /// <summary>
    /// 解析用户输入的清晰度规格优先级
    /// </summary>
    internal static Dictionary<string, int> ParseDfnPriority(DownloadRequest myOption)
    {
        return ParsePriorityList(myOption.DfnPriority);
    }

    // 解析逗号分隔的优先级列表（画质 / 音频音质通用）：去空白、去空项、去重，按下标赋权（越小越优先）
    // 音质名与 id 都可作为输入（如 "杜比全景声" 或 "30250"），排序时按 Dfn 与 Id 各查一次
    internal static Dictionary<string, int> ParsePriorityList(string? value)
    {
        var dict = new Dictionary<string, int>( );
        if (string.IsNullOrEmpty(value))
        {
            return dict;
        }

        // 优先级的键按不变文化转大写，与轨道侧的 ToUpperInvariant 一致，避免区域设置改变键的字面形式
        var tokens = value.Replace("，", ",").Split(',').Select(s => s.ToUpperInvariant( ).Trim( )).Where(s => !string.IsNullOrEmpty(s));
        var index = 0;
        foreach (var token in tokens)
        {
            if (dict.ContainsKey(token)) { continue; }

            dict[token] = index;
            index++;
        }

        return dict;
    }

    /// <summary>
    /// 从 DownloadRequest 构造当前运行的 AppConfig：加载凭据，host 三兄弟为空串/空白时回落官方默认
    /// （避免拼出 https:///... 抛不可读的 UriFormatException）。CLI 三条链路（视频 / 专栏 / 直播）与 serve 共用
    /// </summary>
    public static AppConfig ResolveConfig(DownloadRequest myOption, ApiType api)
    {
        var (cookie, token) = CredentialStore.LoadAll(myOption.Cookie, myOption.AccessToken, api);
        return new AppConfig(
            cookie,
            token,
            string.IsNullOrWhiteSpace(myOption.Host) ? BiliApi.MainHost : myOption.Host.Trim( ),
            string.IsNullOrWhiteSpace(myOption.EpHost) ? BiliApi.MainHost : myOption.EpHost.Trim( ),
            string.IsNullOrWhiteSpace(myOption.TvHost) ? BiliApi.TvHost : myOption.TvHost.Trim( ),
            NormalizeArea(myOption.Area),
            "",
            myOption.UserAgent.Trim( ));
    }

    // Area 是唯一会被拼进官方 API query 的请求字段：取值域只有 hk / tw / th。
    // 白名单收在此处，CLI 与 serve 共用，否则任意文本会作为 area 参数注入 playurl 请求。
    // 命中返回白名单里的规范形式，用户输入的大小写不进入 query
    private static readonly string[] AreaCodes = ["hk", "tw", "th"];

    private static string NormalizeArea(string? area)
    {
        var value = area?.Trim( ) ?? "";
        return AreaCodes.FirstOrDefault(code => code.Equals(value, StringComparison.OrdinalIgnoreCase)) ?? "";
    }

    /// <summary>
    /// 解析外部工具路径，返回不可变快照，由调用方作为 ToolPaths 参数向下透传，serve 并发任务互不踩踏
    /// </summary>
    internal static ToolPaths ResolveToolPaths(DownloadRequest myOption)
    {
        var ffmpeg = ResolveToolPath(myOption.FFmpegPath, "ffmpeg");
        var mp4box = ResolveToolPath(myOption.Mp4boxPath, "mp4box", "MP4Box", "MP4box");

        // 不混流时不强制要求 ffmpeg 存在
        if (myOption.Mux != MuxMode.None && (string.IsNullOrEmpty(ffmpeg) || !File.Exists(ffmpeg)))
        {
            throw new InvalidOperationException("找不到可执行的 ffmpeg 文件");
        }

        string? aria2c = null;
        if (myOption.UseAria2c)
        {
            aria2c = ResolveToolPath(myOption.Aria2cPath, "aria2c");
            if (string.IsNullOrEmpty(aria2c) || !File.Exists(aria2c))
            {
                throw new InvalidOperationException("找不到可执行的 aria2c 文件");
            }
        }

        return new ToolPaths(ffmpeg, mp4box, aria2c);
    }

    // 显式路径不存在时告警再回落：静默回落会让用户以为在用自己指定的版本（GUI 预填路径失效时尤为隐蔽）
    // 探测不到时回落裸命令名，交由进程运行期按 PATH 查找
    private static string ResolveToolPath(string? explicitPath, params string[] names)
    {
        if (!string.IsNullOrEmpty(explicitPath))
        {
            if (File.Exists(explicitPath))
            {
                return explicitPath;
            }

            LogWarn($"指定的 {names[0]} 路径不存在，改用程序目录 / PATH 查找：{explicitPath}");
        }

        return FindExecutable(names) ?? names[0];
    }

    /// <summary>
    /// 处理有冲突的选项。不原地改写入参（DownloadRequest 不可变），返回修正后的副本
    /// 内容字符的冲突（AudioOnly / VideoOnly 互斥等）已由 <see cref="ContentSelector.Resolve"/> 在解析层消解
    /// </summary>
    internal static DownloadRequest HandleConflictingOptions(DownloadRequest myOption)
    {
        return myOption with
        {
            // 手动选择时不能隐藏流
            HideStreams = !myOption.InteractiveQuality && myOption.HideStreams,
        };
    }

    /// <summary>
    /// 解析用户输入的自定义下载输出目录，返回绝对路径。未指定时回落到进程当前目录
    /// </summary>
    internal static string ResolveWorkDir(DownloadRequest myOption)
    {
        if (string.IsNullOrWhiteSpace(myOption.WorkDir))
        {
            return Environment.CurrentDirectory;
        }

        var dir = ValidateWorkDir(myOption.WorkDir);
        LogDebug("本次任务工作目录：{0}", dir);
        return dir;
    }

    /// <summary>
    /// 校验并准备下载输出目录：规范化路径、必要时创建。失败抛 <see cref="WorkDirException"/>
    /// 文案只说明工作目录问题，不带「请升级」之类的误导语
    /// </summary>
    public static string ValidateWorkDir(string raw)
    {
        // NormalizeWorkDir 对空输入返回 null；此处回落进程当前目录，与 ResolveWorkDir 的空值含义一致
        var dir = NormalizeWorkDir(raw) ?? Environment.CurrentDirectory;
        try
        {
            if (!Directory.Exists(dir))
            {
                Directory.CreateDirectory(dir);
            }
        }
        catch (Exception e) when (e is UnauthorizedAccessException or IOException or ArgumentException)
        {
            throw new WorkDirException($"工作目录无效或不可写入：{dir}", e);
        }

        return dir;
    }

    /// <summary>
    /// 把用户输入的工作目录规范化为绝对路径（纯函数，不含任何 IO，便于单测）
    /// 处理：去空白、展开 %VAR%（Windows）/ $VAR（Unix）环境变量、展开开头的 ~ 为用户主目录
    /// 空或纯空白返回 null，调用方据此回落进程当前目录
    /// </summary>
    internal static string? NormalizeWorkDir(string? raw)
    {
        if (string.IsNullOrWhiteSpace(raw))
        {
            return null;
        }

        var expanded = Environment.ExpandEnvironmentVariables(raw.Trim( ));
        if (!OperatingSystem.IsWindows( ))
        {
            expanded = ExpandUnixEnvVars(expanded);
        }

        if (expanded.Length > 0 && expanded[0] == '~')
        {
            var home = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
            expanded = home.Length == 0
                ? expanded[1..]
                : Path.Combine(home, expanded[1..].TrimStart('/', '\\'));
        }

        return Path.GetFullPath(expanded);
    }

    // .NET 的 Environment.ExpandEnvironmentVariables 只展开 %VAR%（Windows / Unix 均适用）
    // 不处理 Unix 的 $VAR / ${VAR}。这里仅对 Unix 补一个最小替换：把 $NAME / ${NAME} 换成对应
    // 环境变量的值（缺失则替换为空），不处理通配 / 命令 / 转义。Windows 端由上面的原生调用负责，不走这里
    private static string ExpandUnixEnvVars(string s)
    {
        var builder = new StringBuilder(s.Length);
        for (var i = 0; i < s.Length; i++)
        {
            if (s[i] != '$' || i + 1 >= s.Length)
            {
                builder.Append(s[i]);
                continue;
            }

            if (s[i + 1] == '{')
            {
                var end = s.IndexOf('}', i + 2);
                if (end < 0) { builder.Append(s[i]); continue; }

                builder.Append(Environment.GetEnvironmentVariable(s[(i + 2)..end]));
                i = end;
                continue;
            }

            if (!IsEnvNameStart(s[i + 1])) { builder.Append(s[i]); continue; }

            var j = i + 1;
            while (j < s.Length && IsEnvNameChar(s[j])) { j++; }

            builder.Append(Environment.GetEnvironmentVariable(s[(i + 1)..j]));
            i = j - 1;
        }

        return builder.ToString( );
    }

    private static bool IsEnvNameStart(char c)
    {
        return c is (>= 'a' and <= 'z') or (>= 'A' and <= 'Z') or '_';
    }

    private static bool IsEnvNameChar(char c)
    {
        return IsEnvNameStart(c) || (c >= '0' && c <= '9');
    }
}
