#pragma warning disable CA2227 // 排序回写/分 P 拷贝/解析替换需整体替换集合，保留 setter

using System.Collections.Generic;

namespace BBDown.Core.Opus;

/// <summary>
/// 专栏/图文动态的段落类型。命名与 B 站 opus 接口的 <c>para_type</c> 一致，但渲染时按结构探测填充，不依赖枚举值
/// </summary>
public enum OpusParagraphKind
{
    /// <summary>
    /// 未识别，渲染时跳过
    /// </summary>
    Unknown = 0,
    /// <summary>
    /// 文本段落
    /// </summary>
    Text,
    /// <summary>
    /// 标题
    /// </summary>
    Heading,
    /// <summary>
    /// 图片
    /// </summary>
    Image,
    /// <summary>
    /// 分隔线
    /// </summary>
    Divider,
    /// <summary>
    /// 引用
    /// </summary>
    Quote,
    /// <summary>
    /// 列表
    /// </summary>
    List,
    /// <summary>
    /// 代码块
    /// </summary>
    Code,
    /// <summary>
    /// 链接卡片
    /// </summary>
    LinkCard,
}

/// <summary>
/// 列表编号样式
/// </summary>
public enum OpusListStyle
{
    /// <summary>
    /// 无序列表
    /// </summary>
    Unordered = 0,
    /// <summary>
    /// 有序列表
    /// </summary>
    Ordered,
}

/// <summary>
/// 行内文本节点（兼容 opus/detail 的 <c>type:"TEXT_NODE_TYPE_WORD"</c> 与 article/view 的 <c>node_type:1</c> 两种 schema）
/// </summary>
public sealed class OpusTextNode
{
    /// <summary>
    /// 文本内容
    /// </summary>
    public string Text { get; set; } = "";
    /// <summary>
    /// 链接地址；为空表示普通文本
    /// </summary>
    public string? Url { get; set; }
    /// <summary>
    /// 是否加粗
    /// </summary>
    public bool Bold { get; set; }
    /// <summary>
    /// 字号；`0` 表示沿用正文
    /// </summary>
    public int FontSize { get; set; }
    /// <summary>
    /// 是否为公式
    /// </summary>
    public bool IsFormula { get; set; }
    /// <summary>
    /// 公式的 LaTeX 源；非公式为空
    /// </summary>
    public string? FormulaLatex { get; set; }
    /// <summary>Text 已是可直接输出的 Markdown（旧版 HTML 转换产物），渲染时跳过行内转义。</summary>
    public bool IsRawMarkdown { get; set; }
}

/// <summary>
/// 专栏或图文中的一张图片
/// </summary>
public sealed class OpusImage
{
    /// <summary>
    /// 图片地址
    /// </summary>
    public string Url { get; set; } = "";
    /// <summary>
    /// 图注
    /// </summary>
    public string Caption { get; set; } = "";
    /// <summary>
    /// 宽度，像素；`0` 表示未给出
    /// </summary>
    public int Width { get; set; }
    /// <summary>
    /// 高度，像素；`0` 表示未给出
    /// </summary>
    public int Height { get; set; }
}

/// <summary>
/// 列表项
/// </summary>
public sealed class OpusListItem
{
    /// <summary>
    /// 层级，从 `0` 开始
    /// </summary>
    public int Level { get; set; }
    /// <summary>
    /// 同一层内的序号
    /// </summary>
    public int Order { get; set; }
    /// <summary>
    /// 行内节点
    /// </summary>
    public List<OpusTextNode> Nodes { get; set; } = [];
}

/// <summary>
/// 专栏或图文的一个段落
/// </summary>
public sealed class OpusParagraph
{
    /// <summary>
    /// 段落类型
    /// </summary>
    public OpusParagraphKind Kind { get; set; } = OpusParagraphKind.Unknown;
    /// <summary>仅 <see cref="Kind"/> 为 <see cref="OpusParagraphKind.Heading"/> 时有效，取值 2 或 3（不产出 H1，避免与文档标题冲突）。</summary>
    public int HeadingLevel { get; set; }
    /// <summary>
    /// 文本节点；图片与列表段落可为空
    /// </summary>
    public List<OpusTextNode> TextNodes { get; set; } = [];
    /// <summary>
    /// 段落内的图片
    /// </summary>
    public List<OpusImage> Images { get; } = [];
    /// <summary>
    /// 代码语言；空串不标注
    /// </summary>
    public string CodeLang { get; set; } = "";
    /// <summary>
    /// 代码内容
    /// </summary>
    public string Code { get; set; } = "";
    /// <summary>
    /// 列表编号样式
    /// </summary>
    public OpusListStyle ListStyle { get; set; } = OpusListStyle.Unordered;
    /// <summary>
    /// 列表项
    /// </summary>
    public List<OpusListItem> ListItems { get; } = [];
    /// <summary>
    /// 链接卡片标题
    /// </summary>
    public string LinkTitle { get; set; } = "";
    /// <summary>
    /// 链接卡片地址
    /// </summary>
    public string LinkUrl { get; set; } = "";
}

/// <summary>
/// 专栏（cv）或图文动态（opus）的领域模型，与具体接口解耦。所有字符串字段默认空串，调用方无需判空
/// </summary>
public sealed class OpusDocument
{
    /// <summary>
    /// 标题
    /// </summary>
    public string Title { get; set; } = "";
    /// <summary>
    /// 作者名称
    /// </summary>
    public string AuthorName { get; set; } = "";
    /// <summary>
    /// 作者 mid
    /// </summary>
    public string AuthorMid { get; set; } = "";
    /// <summary>
    /// 发布时间，Unix 秒
    /// </summary>
    public long PublishTime { get; set; }
    /// <summary>
    /// 话题标签
    /// </summary>
    public List<string> Tags { get; } = [];
    /// <summary>
    /// 摘要
    /// </summary>
    public string Summary { get; set; } = "";
    /// <summary>
    /// 图文动态 id
    /// </summary>
    public string OpusId { get; set; } = "";
    /// <summary>
    /// 专栏 id
    /// </summary>
    public string CvId { get; set; } = "";
    /// <summary>评论区类型代码与对象 id：专栏文章固定 12/{CvId}；图文动态取 opus/detail 下发的 basic.comment_type / comment_id_str。0 为无评论区</summary>
    public int CommentType { get; set; }
    /// <summary>
    /// 评论区对象 id
    /// </summary>
    public string CommentOid { get; set; } = "";
    /// <summary>
    /// 原文地址
    /// </summary>
    public string SourceUrl { get; set; } = "";
    /// <summary>
    /// 正文段落
    /// </summary>
    public List<OpusParagraph> Paragraphs { get; set; } = [];
}
