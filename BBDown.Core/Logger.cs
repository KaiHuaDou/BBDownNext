using BBDown.Core.Logging;

namespace BBDown.Core;

/// <summary>
/// 业务消息发射门面：只产生消息（转 MessageBus.Publish），不渲染
/// 展示由宿主决定——CLI 控制台渲染器 / GUI 窗口日志区 / serve 事件流桥接
/// </summary>
public static class Logger
{
    // 服务器可控文本（标题 / 接口 message 等）经日志输出，含 CRLF 可伪造日志行：业务日志统一单行化
    // LogDebug 保持原样：调试转储本就是多行服务器原始内容，且须显式开启 --debug 才会产出
    // time：定宽表格类输出（多行状态行）关掉时间戳前缀，否则行首排布被破坏
    /// <summary>
    /// 发射 Info 消息
    /// </summary>
    /// <param name="text">消息内容，交由宿主渲染</param>
    /// <param name="enter">是否在消息后换行</param>
    /// <param name="time">是否在行首加时间戳</param>
    public static void Log(object text, bool enter = true, bool time = true)
    {
        MessageBus.Publish(LogLevel.Info, SingleLine(text), enter: enter, showTime: time);
    }

    /// <summary>
    /// 发射 Error 消息
    /// </summary>
    /// <param name="text">消息内容</param>
    public static void LogError(object text)
    {
        MessageBus.Publish(LogLevel.Error, SingleLine(text));
    }

    /// <summary>强调消息（CLI 渲染为高亮色），仍属 Info 级别。</summary>
    public static void LogColor(object text, bool time = true)
    {
        MessageBus.Publish(LogLevel.Info, SingleLine(text), emphasized: true, showTime: time);
    }

    /// <summary>
    /// 发射 Warn 消息
    /// </summary>
    /// <param name="text">消息内容</param>
    /// <param name="time">是否在行首加时间戳</param>
    public static void LogWarn(object text, bool time = true)
    {
        MessageBus.Publish(LogLevel.Warn, SingleLine(text), showTime: time);
    }

    /// <summary>
    /// 发射 Debug 消息；仅在 `Config.DebugLog` 开启时产出
    /// </summary>
    /// <param name="toFormat">组合格式串</param>
    /// <param name="args">格式参数</param>
    public static void LogDebug(string toFormat, params object[] args)
    {
        if (!Config.DebugLog)
        {
            return;
        }

        var text = args.Length > 0 ? string.Format(toFormat, args).Trim( ) : toFormat;
        MessageBus.Publish(LogLevel.Debug, text);
    }

    private static string SingleLine(object text)
    {
        return text.ToString( )?.Replace('\r', ' ').Replace('\n', ' ') ?? "";
    }
}