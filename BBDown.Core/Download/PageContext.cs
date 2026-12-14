using BBDown.Core.Entity;

namespace BBDown.Core.Download;

/// <summary>
/// 单个分 P 的路径与元数据，供文件名模板与混流使用
/// </summary>
/// <param name="Page">分 P 实体</param>
/// <param name="Title">视频主标题</param>
/// <param name="Desc">视频简介</param>
/// <param name="EpisodeTitle">分 P 标题</param>
/// <param name="TempDir">该分 P 的临时目录，绝对路径</param>
/// <param name="VideoPath">视频轨路径</param>
/// <param name="AudioPath">音频轨路径</param>
/// <param name="CoverPath">封面路径；未下载封面时为空</param>
/// <param name="CoverUrl">封面地址</param>
/// <param name="PubTime">发布时间，Unix 秒；收藏夹、番剧与合集取各自接口的值</param>
/// <param name="PagesCount">该稿件的分 P 总数</param>
/// <param name="DeleteCoverAfterMux">混流后是否删除独立封面文件</param>
/// <param name="IsPreview">是否为充电试看片段，产物文件名带 <c>[试看]</c> 前缀</param>
public sealed record PageContext(
    Page Page,
    string Title,
    string Desc,
    string EpisodeTitle,
    string TempDir,
    string VideoPath,
    string AudioPath,
    string CoverPath,
    string CoverUrl,
    long PubTime,
    int PagesCount,
    bool DeleteCoverAfterMux,
    bool IsPreview = false
);
