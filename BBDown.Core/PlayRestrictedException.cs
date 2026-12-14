using System;

namespace BBDown.Core;

/// <summary>
/// 播放范围明确不可播（PLAY_NONE）或接口给出限制原因时抛出，重试不会改变结果，由重试层按不可重试处理
/// public 是 CA1064 的硬要求（AnalysisLevel=latest-all）
/// </summary>
public sealed class PlayRestrictedException : Exception
{
    /// <inheritdoc/>
    public PlayRestrictedException( ) { }

    /// <inheritdoc/>
    public PlayRestrictedException(string message) : base(message) { }

    /// <inheritdoc/>
    public PlayRestrictedException(string message, Exception innerException) : base(message, innerException) { }
}
