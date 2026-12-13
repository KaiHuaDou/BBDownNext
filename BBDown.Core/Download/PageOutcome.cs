namespace BBDown.Core.Download;

// NoProduct 为 true 表示本分 P 没有产出可归档的媒体成品：--info-only、无轨道、跳过已存在、--mux none、混流失败、纯附属产物
// 纯附属产物返回它时文件已写出，但不记归档；Preview 为 true 表示产出的是充电试看片段，同样不记归档
public readonly record struct PageOutcome(
    bool NoProduct,
    string SavePath,
    bool Preview = false)
{
    public static PageOutcome None( )
    {
        return new(true, "");
    }

    public static PageOutcome Done(string savePath)
    {
        return new(false, savePath);
    }
}
