using System;
using System.IO;
using System.Text.Json;

using BBDown.Core.Download;
using BBDown.Sample;

// 外部后处理协议示例（PROTOCOL.md）：读取主程序写入的请求 JSON，把轨道写到 DestPath
// 请求反序列化使用插件自己的源生成上下文 SampleJsonContext，AOT 下不依赖运行时反射
// 退出码 0 且产物存在时主程序用产物覆盖原轨；实际插件把复制换成解密或转码
if (args.Length != 1)
{
    Console.WriteLine("用法：BBDown.Sample <请求 JSON 路径>");
    return 2;
}

PostProcessRequest? request;
try
{
    request = JsonSerializer.Deserialize(File.ReadAllText(args[0]), SampleJsonContext.Default.PostProcessRequest);
}
catch (Exception ex)
{
    Console.WriteLine($"请求 JSON 无法解析：{ex.Message}");
    return 2;
}

if (request is null)
{
    Console.WriteLine("请求 JSON 为空");
    return 2;
}

Console.WriteLine($"收到请求：Aid={request.Aid} Cid={request.Cid} Kind={request.Kind}");
Console.WriteLine($"轨道：{request.TrackPath} -> {request.DestPath}");

if (!File.Exists(request.TrackPath))
{
    Console.WriteLine($"轨道文件不存在：{request.TrackPath}");
    return 1;
}

try
{
    // 先清理同名旧产物，避免本次失败时主程序把残留文件当成本次产物
    File.Delete(request.DestPath);
    var destDir = Path.GetDirectoryName(request.DestPath);
    if (!string.IsNullOrEmpty(destDir))
    {
        Directory.CreateDirectory(destDir);
    }
    File.Copy(request.TrackPath, request.DestPath);
    Console.WriteLine($"已写出产物：{request.DestPath}");
    return 0;
}
catch (Exception ex)
{
    Console.WriteLine($"处理失败：{ex.Message}");
    return 1;
}
