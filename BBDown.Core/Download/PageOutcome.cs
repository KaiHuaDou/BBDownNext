namespace BBDown.Core.Download;

/// <summary>
/// 单个分 P 的下载结果
/// </summary>
/// <param name="NoProduct">没有可归档的媒体成品：--info-only、无轨道、跳过已存在、--mux none、混流失败或纯附属产物</param>
/// <param name="SavePath">成品路径；无成品时为空</param>
/// <param name="Preview">产出的是充电试看片段，不记归档</param>
public readonly record struct PageOutcome(
    bool NoProduct,
    string SavePath,
    bool Preview = false)
{
    /// <summary>
    /// 以「无成品」构造结果
    /// </summary>
    public static PageOutcome None( )
    {
        return new(true, "");
    }

    /// <summary>
    /// 以成品路径构造成功结果
    /// </summary>
    /// <param name="savePath">成品文件路径</param>
    public static PageOutcome Done(string savePath)
    {
        return new(false, savePath);
    }
}
