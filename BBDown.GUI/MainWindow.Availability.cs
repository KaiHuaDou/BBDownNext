#pragma warning disable CS8602 // Avalonia 源生成的 x:Name 控件字段可空

using System.Collections.Generic;
using System.Linq;

using Avalonia.Interactivity;

using BBDown.Core.Download;

namespace BBDown.GUI;

/// <summary>
/// 控件可用性联动：界面「可用」的选项与「实际生效」的选项保持同步
/// 单点刷新，任何相关事件只调 <see cref="RefreshAvailability"/>；禁用不清空值，ReadOptions 照读、Core 自然失效
/// 批改期间（<see cref="ApplyDepth"/> 非 0）只记脏标记：逐项赋值会触发十余次控件事件，
/// 逐次重算等于对着半应用的模型算十余遍，退出最外层批改时补一次真刷新即可
/// </summary>
public partial class MainWindow
{
    /// <summary>选项批量回填的嵌套层数；非 0 时可用性刷新只记脏标记</summary>
    private int ApplyDepth;

    private bool AvailabilityDirty;

    /// <summary>可影响可用性的控件事件统一入口：复选框、评论数框、混流格式选择共用</summary>
    private void AvailabilityInputChanged(object? o, RoutedEventArgs e)
    {
        RefreshAvailability( );
    }

    private void RefreshAvailability( )
    {
        if (ApplyDepth > 0)
        {
            AvailabilityDirty = true;
            return;
        }

        var info = UrlDetector.Describe(TargetBox.Text);
        var mode = info is null ? null : ModeOf(info.Kind);
        var content = ContentSelector.FromNormalizedString(ReadContent( ));
        var infoOnly = InfoOnlyCheckBox.IsChecked == true;
        var comments = (int) (CommentsCountBox.Value ?? 0);
        var mux = ReadMux( );

        ApplyContentArea(mode, infoOnly, comments);
        ApplyDownloadArea(mode, infoOnly, mux);
        ApplyEnvironmentArea(mode, infoOnly, UseAria2cCheckBox.IsChecked == true, mux);
        ApplyParserArea(mode);
        var warnings = ContentWarnings(info is not null, mode, content, comments, infoOnly);
        if (UposHostWarning( ) is { } uposError)
        {
            warnings = warnings is null ? uposError : $"{warnings}；{uposError}";
        }

        ApplyTargetLine(info, warnings);
    }

    private static ContentMode? ModeOf(TargetKind kind)
    {
        return kind switch
        {
            TargetKind.Video or TargetKind.Pgc => ContentMode.Video,
            TargetKind.Opus => ContentMode.Opus,
            TargetKind.Audio => ContentMode.Audio,
            TargetKind.Live => ContentMode.Live,
            TargetKind.Mixed => ContentMode.Mixed,
            _ => null,
        };
    }

    // Video 域含未识别目标（不联动）与空间动态（视频部分跟随内容勾选）
    private static bool VideoLike(ContentMode? mode)
    {
        return mode is null or ContentMode.Video or ContentMode.Mixed;
    }

    // 评论选项对视频域与专栏 / 图文域都生效；其余选项维持各自域
    private static bool Commentable(ContentMode? mode)
    {
        return VideoLike(mode) || mode is ContentMode.Opus;
    }

    private static bool HasBothAv(DownloadContent content)
    {
        return (content & (DownloadContent.Audio | DownloadContent.Video)) == (DownloadContent.Audio | DownloadContent.Video);
    }

    // 弹幕 / 评论的格式与条数是输出选项，不因内容项未勾选而禁用（缺失组合由警告行提示，与 Core 的警告规则一致）
    // 评论条数为 0 时不下载评论，排序与格式随之失效
    private void ApplyContentArea(ContentMode? mode, bool infoOnly, int comments)
    {
        var videoLike = VideoLike(mode);
        var commentRow = Commentable(mode) && comments > 0;

        ContentGrid.IsEnabled = !infoOnly && mode is not ContentMode.Live;
        foreach (var item in ContentItems.Items.Cast<ContentOption>( ))
        {
            item.IsEnabled = mode switch
            {
                null => true,
                ContentMode.Video => item.Key is not ('i' or 'A' or 'M'),
                ContentMode.Mixed => true,
                ContentMode.Opus => item.Key is 'i' or 'A' or 'M' or 'o' or 'O',
                ContentMode.Audio => item.Key is 'a',
                _ => false,
            };
        }

        PagesBox.IsEnabled = videoLike;
        InteractivePagesCheckBox.IsEnabled = videoLike;
        ShowAllCheckBox.IsEnabled = videoLike;
        AllowPreviewCheckBox.IsEnabled = videoLike;
        CommentsCountBox.IsEnabled = Commentable(mode);
        SortHotRadioButton.IsEnabled = commentRow;
        SortTimeRadioButton.IsEnabled = commentRow;
        CommentFormatPanel.IsEnabled = !infoOnly;
        CommentJsonCheckBox.IsEnabled = commentRow;
        CommentTxtCheckBox.IsEnabled = commentRow;
        DanmakuFormatPanel.IsEnabled = !infoOnly;
        DanmakuXmlCheckBox.IsEnabled = videoLike;
        DanmakuAssCheckBox.IsEnabled = videoLike;
    }

    // 混流方式 / 混流音频语言 / 后处理是输出配置，不随内容勾选闪烁（缺 a / v 的组合由警告行提示）
    // 可用性只随三个确定性输入变化：目标域、混流方式、仅解析
    private void ApplyDownloadArea(ContentMode? mode, bool infoOnly, string mux)
    {
        var videoLike = VideoLike(mode);

        SingleThreadCheckBox.IsEnabled = videoLike && !infoOnly;
        SaveRecordsCheckBox.IsEnabled = videoLike && !infoOnly;
        StopOnErrorCheckBox.IsEnabled = videoLike && !infoOnly;
        MtimeCheckBox.IsEnabled = videoLike && mux != "none" && !infoOnly;
        HideStreamsCheckBox.IsEnabled = videoLike && !infoOnly;
        EncodingFirstCheckBox.IsEnabled = videoLike && !infoOnly;
        NoForceHttpCheckBox.IsEnabled = videoLike && !infoOnly;
        UposHostBox.IsEnabled = videoLike && !infoOnly;
        DebugCheckBox.IsEnabled = !infoOnly;
        DelayPerPageBox.IsEnabled = videoLike && !infoOnly;
        MaxRetryBox.IsEnabled = videoLike && !infoOnly;
        MultiFilePatternBox.IsEnabled = videoLike && !infoOnly;
        MuxBox.IsEnabled = videoLike && !infoOnly;
        LangBox.IsEnabled = videoLike && mux != "none" && !infoOnly;
        PostProcessPathBox.IsEnabled = videoLike && !infoOnly;
        BrowsePostProcessButton.IsEnabled = videoLike && !infoOnly;
        FilePatternBox.IsEnabled = mode is not ContentMode.Live && !infoOnly;
        NamingVariablesExpander.IsEnabled = mode is not ContentMode.Live && !infoOnly;
    }

    private void ApplyEnvironmentArea(ContentMode? mode, bool infoOnly, bool useAria, string mux)
    {
        var aria = mode is not ContentMode.Live && !infoOnly;
        var ffmpeg = mode is not (ContentMode.Opus or ContentMode.Audio);
        var mp4box = VideoLike(mode) && mux == "mp4box";

        UseAria2cCheckBox.IsEnabled = aria;
        Aria2cPathBox.IsEnabled = aria && useAria;
        BrowseAria2cButton.IsEnabled = aria && useAria;
        Aria2cArgsBox.IsEnabled = aria && useAria;
        FFmpegPathBox.IsEnabled = ffmpeg;
        BrowseFfmpegButton.IsEnabled = ffmpeg;
        Mp4boxPathBox.IsEnabled = mp4box;
        BrowseMp4boxButton.IsEnabled = mp4box;
    }

    private void ApplyParserArea(ContentMode? mode)
    {
        var videoLike = VideoLike(mode);

        VideoAscendingCheckBox.IsEnabled = videoLike;
        AudioAscendingCheckBox.IsEnabled = videoLike;
        InteractiveQualityCheckBox.IsEnabled = videoLike;
        ApiWebRadioButton.IsEnabled = videoLike;
        ApiTvRadioButton.IsEnabled = videoLike;
        ApiAppRadioButton.IsEnabled = videoLike;
        ApiIntlRadioButton.IsEnabled = videoLike;
        EncodingPriorityPicker.IsEnabled = videoLike;
        DfnPriorityPicker.IsEnabled = videoLike;
        AudioQualityPicker.IsEnabled = videoLike;
        LiveQualityBox.IsEnabled = mode is null or ContentMode.Live;
    }

    // 识别结果与内容警告同处一行；警告存在时整行转用提示色，避免两种颜色挤在一行
    private void ApplyTargetLine(TargetInfo? info, string? warnings)
    {
        if (info is null)
        {
            TargetHintText.Text = "未能识别";
            TargetHintText.Foreground = ThemeBrush.Get(ThemeBrush.Hint);
            return;
        }

        TargetHintText.Text = warnings is null ? $"✓ {info.Description}" : $"✓ {info.Description} · {warnings}";
        TargetHintText.Foreground = ThemeBrush.Get(warnings is null ? ThemeBrush.Ok : ThemeBrush.Waiting);
    }

    private string? UposHostWarning( )
    {
        DownloadNodes.Parse(ReadUposHost( ), out var error);
        return error;
    }

    private string? ContentWarnings(bool hasTarget, ContentMode? mode, DownloadContent content, int comments, bool infoOnly)
    {
        if (!hasTarget || infoOnly)
        {
            return null;
        }

        List<string> warnings = [];
        if (VideoLike(mode))
        {
            if ((content & (DownloadContent.MuxCover | DownloadContent.MuxMetadata)) != 0 && !HasBothAv(content))
            {
                warnings.Add("封面嵌入（C）与元数据（m）需同时勾选音频与视频");
            }

            if ((content & (DownloadContent.Danmaku | DownloadContent.DanmakuFull)) != 0
                && DanmakuXmlCheckBox.IsChecked != true
                && DanmakuAssCheckBox.IsChecked != true)
            {
                warnings.Add("未选择弹幕格式，按默认 xml + ass 下载");
            }
        }

        if (Commentable(mode) && comments > 0 && (content & (DownloadContent.Comments | DownloadContent.FullComments)) == 0)
        {
            warnings.Add("未勾选评论（o / O），评论条数不生效");
        }

        return warnings.Count == 0 ? null : string.Join("；", warnings);
    }
}
