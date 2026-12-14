using System;
using System.Collections.Frozen;
using System.Collections.Generic;
using System.Linq;

namespace BBDown.Core;

/// <summary>
/// 解析与混流的固定取值：清晰度表、编码名与调试开关
/// </summary>
public static class Config
{
    //日志级别（进程级 ambient，仅由 SetDebugLog 在启动时设置一次；日志调用遍及全局，不适合逐层透传）
    /// <summary>
    /// 调试日志开关，进程级；由宿主在启动时设置
    /// </summary>
    public static bool DebugLog { get; private set; }

    // 杜比视界清晰度标识，下载时需据此判断 ffmpeg 版本是否支持并切换 mp4box 封装
    /// <summary>
    /// 杜比视界的清晰度 id
    /// </summary>
    public const string DolbyVisionQn = "126";

    // 智能修复（AI 超分）档位。仅番剧/课程下发，需登录且大会员
    /// <summary>
    /// 画质修复（AI 超分）的清晰度 id
    /// </summary>
    public const string AiRepairQn = "100";

    // playurl 能力位掩码：16 dash|64 HDR|128 4K|256 杜比音|512 杜比视界|1024 8K|2048 AV1
    /// <summary>
    /// 网页 playurl 请求的功能位
    /// </summary>
    public const int Fnval = 4048;

    // 8192 位 = 智能修复。仅 PGC(/pgc/、/pugv/) 端点接受
    // UGC 的 /x/player/wbi/playurl 带上该位会直接返回 -400，故必须按端点分发
    /// <summary>
    /// 番剧 playurl 请求的功能位，在 `Fnval` 上追加付费相关位
    /// </summary>
    public const int FnvalPgc = Fnval | 8192; // 12240

    // 按画质从高到低排列，MaxQn 依赖该顺序；B 站新增档位时按档位插入正确位置
    private static readonly (string Qn, string Name)[] Qualities =
    [
        ("127", "8K 超高清"),
        ("126", "杜比视界"),
        ("125", "HDR 真彩"),
        // HDR Vivid（qn=129）为 APP 端档位，Web 请求不会下发；仍登记画质名与排序位
        // 防止 APP 通道解析出的轨道被当成未知清晰度丢到排序末尾
        ("129", "HDR Vivid"),
        ("120", "4K 超清"),
        ("116", "1080P 高帧率"),
        ("112", "1080P 高码率"),
        ("80", "1080P 高清"),
        // 智能修复是 AI 超分产物，源分辨率常低于原生 1080P，但 qn 数值 (100) 大于 80
        // 默认不抢占原生 1080P，需要时以 -q "智能修复" 显式指定
        ("100", "智能修复"),
        ("74", "720P 高帧率"),
        ("64", "720P 高清"),
        ("48", "720P 高清"),
        ("32", "480P 清晰"),
        ("16", "360P 流畅"),
        ("6", "240P 流畅"),
        ("5", "144P 流畅"),
    ];

    // 音频音质（按码率从高到低，与播放页排序一致）
    // 30250 由 GetAudioQualityName 按 dolby.type 区分「杜比音效 / 杜比全景声」，不在此表登记，故不会进入 AudioQualityNames
    private static readonly (string Id, string Name)[] AudioQualities =
    [
        ("30251", "Hi-Res 无损"),
        ("30280", "192K"),
        ("30232", "132K"),
        ("30216", "64K"),
    ];

    private static readonly FrozenDictionary<string, string> QualityNameMap =
        Qualities.ToFrozenDictionary(q => q.Qn, q => q.Name);

    private static readonly FrozenDictionary<string, string> AudioQualityNameMap =
        AudioQualities.ToFrozenDictionary(q => q.Id, q => q.Name);

    // 杜比音质双态名（id 30250 按 dolby.type 区分），GetAudioQualityName 与音质名清单共用同一字面量
    /// <summary>
    /// 杜比全景声的音质名
    /// </summary>
    public const string DolbyAtmosQualityName = "杜比全景声";
    /// <summary>
    /// 杜比音效的音质名
    /// </summary>
    public const string DolbyQualityName = "杜比音效";

    // 编码优先级候选：视频名与 TrackFactory.VideoCodec 输出一致，音频名与 NormalizeAudioCodec 输出经
    // Entity.ShortCodecs 的大写去连字符形式一致（E-AC-3 → EAC3），排序键解析侧同样按该形式归一
    /// <summary>
    /// 编码名表，按优先级从高到低
    /// </summary>
    public static readonly string[] EncodingNames = ["HEVC", "AV1", "AVC", "FLAC", "EAC3", "M4A"];

    // 画质名清单（高 → 低，同名双 qn 去重），排序键为 GetQualityName 的输出
    /// <summary>
    /// 清晰度名表，从高到低
    /// </summary>
    public static IReadOnlyList<string> QualityNameList { get; } = [.. Qualities.Select(q => q.Name).Distinct( )];

    // 音质名清单（码率高 → 低，30250 的两个杜比名按 GetAudioQualityName 的输出补齐）
    /// <summary>
    /// 音质名表，从高到低
    /// </summary>
    public static IReadOnlyList<string> AudioQualityNameList { get; } =
        [DolbyAtmosQualityName, .. AudioQualities.Select(q => q.Name), DolbyQualityName];

    // Qualities 的 qn 顺序缓存为数组，供 QualityRank 在每次轨道排序比较时 O(1) 查下标
    // 避免对每对比较都重新投影一次 Qualities
    private static readonly string[] QualityOrder = [.. Qualities.Select(q => q.Qn)];

    /// <summary>
    /// 最高清晰度的 qn
    /// </summary>
    public static string MaxQn => Qualities[0].Qn;

    // B 站随时可能下发未收录的 qn，回落到原始值而不是抛 KeyNotFoundException
    /// <summary>
    /// 按 qn 取清晰度名；未收录的 qn 返回带原值的提示文案
    /// </summary>
    /// <param name="qn">清晰度 id</param>
    public static string GetQualityName(string qn)
    {
        return QualityNameMap.TryGetValue(qn, out var name) ? name : $"未知清晰度 (qn={qn})";
    }

    // dolby.type：1=普通杜比音效，2=全景杜比音效；仅 id 30250 需要区分，其余按 id 直接映射
    // 未知 id 回落到原始值，避免抛 KeyNotFoundException
    /// <summary>
    /// 按音质 id 取名称；30250 按 `dolbyType` 区分全景声与杜比音效
    /// </summary>
    /// <param name="id">音质 id</param>
    /// <param name="dolbyType">杜比的 `type`：`1` 音效，`2` 全景声</param>
    public static string GetAudioQualityName(string id, int dolbyType = 0)
    {
        if (id == "30250")
        {
            return dolbyType == 2 ? DolbyAtmosQualityName : DolbyQualityName;
        }

        return AudioQualityNameMap.TryGetValue(id, out var name) ? name : $"未知音质 (id={id})";
    }

    // 轨道排序权重（越小越优先），以 Qualities 的排列为准
    // 未收录的新档位按 qn 数值算插入位，与同位次的已知档位并列（再由码率决胜）
    // 不会被一律甩到末尾——B 站新增档位时不至于被当成最低画质
    /// <summary>
    /// 返回清晰度的排序权重，越小越优先；未收录的档位按 qn 数值插入
    /// </summary>
    /// <param name="qn">清晰度 id</param>
    public static int QualityRank(string qn)
    {
        var index = Array.IndexOf(QualityOrder, qn);
        if (index >= 0)
        {
            return index;
        }

        return int.TryParse(qn, out var value)
            ? Qualities.Count(q => int.Parse(q.Qn) > value)
            : Qualities.Length;
    }

    // 仅允许在启动装配阶段调用，避免任意代码点改动全局状态
    /// <summary>
    /// 设置调试日志开关；仅应在启动装配阶段调用
    /// </summary>
    /// <param name="on">是否开启</param>
    public static void SetDebugLog(bool on)
    {
        DebugLog = on;
    }
}
