using System;
using System.Buffers.Binary;
using System.IO;
using System.IO.Compression;

namespace BBDown.Core.Util;

internal static class GrpcUtil
{
    /// <summary>
    /// 按 gRPC 帧格式解包：1 字节压缩标志 + 4 字节大端长度 + 报文体
    /// </summary>
    public static byte[] ReadMessage(byte[] data)
    {
        if (data.Length < 5)
        {
            throw new InvalidDataException($"gRPC 响应帧头不足 5 字节 (实际 {data.Length} 字节)");
        }

        var compressed = data[0] == 1;
        var size = BinaryPrimitives.ReadInt32BigEndian(data.AsSpan(1, 4));
        if (size < 0 || 5L + size > data.Length)
        {
            throw new InvalidDataException($"gRPC 帧头声明报文体 {size} 字节，实际只有 {data.Length - 5} 字节");
        }

        var body = data[5..(5 + size)];
        return compressed ? GzipDecompress(body) : body;
    }

    /// <summary>
    /// 给请求载荷添加头部信息
    /// </summary>
    public static byte[] PackMessage(byte[] input)
    {
        using var stream = new MemoryStream( );
        using (var writer = new BinaryWriter(stream))
        {
            var comp = GzipCompress(input);
            Span<byte> reverse = stackalloc byte[4];
            writer.Write((byte) 1);
            BinaryPrimitives.WriteInt32BigEndian(reverse, comp.Length);
            writer.Write(reverse);
            writer.Write(comp);
        }

        return stream.ToArray( );
    }

    private static byte[] GzipCompress(byte[] data)
    {
        using var output = new MemoryStream( );
        using (var comp = new GZipStream(output, CompressionMode.Compress))
        {
            comp.Write(data, 0, data.Length);
        }

        return output.ToArray( );
    }

    private static byte[] GzipDecompress(byte[] data)
    {
        using var output = new MemoryStream( );
        using (var input = new MemoryStream(data))
        {
            using var decomp = new GZipStream(input, CompressionMode.Decompress);
            decomp.CopyTo(output);
        }

        return output.ToArray( );
    }
}

/// <summary>
/// gRPC 响应：<c>Status</c> / <c>Message</c> 取自 <c>grpc-status</c> 与 <c>grpc-message</c>（缺失时为 null），
/// <c>Frame</c> 是未经帧解析的响应体，配 <see cref="GrpcUtil.ReadMessage"/> 得到 protobuf 载荷
/// </summary>
internal readonly record struct GrpcReply(string? Status, string? Message, byte[] Frame)
{
    /// <summary>状态缺失或为 0 时视为成功；个别代理会剥离 trailer，此时响应体仍由调用方解析校验</summary>
    public bool Ok => Status is null or "0";
}
