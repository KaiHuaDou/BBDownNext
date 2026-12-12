namespace BBDown.Core.Entity;

/// <summary>
/// 播放器接口下发的字幕条目：语言标签与下载地址
/// </summary>
public readonly record struct PlayerSubtitleRef(string Lan, string Url);
