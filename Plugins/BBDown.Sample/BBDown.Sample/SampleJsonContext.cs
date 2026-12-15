using System.Text.Json.Serialization;

using BBDown.Core.Download;

namespace BBDown.Sample;

// AOT 源生成器上下文：协议请求的字段定义来自 BBDown.Core 的 PostProcessRequest
// 插件按自身程序集生成上下文，发布裁剪后仍可反序列化请求 JSON
[JsonSerializable(typeof(PostProcessRequest))]
internal partial class SampleJsonContext : JsonSerializerContext;
