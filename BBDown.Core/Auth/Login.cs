using System;
using System.IO;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;

using QRCoder;

using static BBDown.Core.Logger;

namespace BBDown.Core.Auth;

public static partial class Login
{
    /// <summary>
    /// 扫码状态
    /// </summary>
    public enum QrState
    {
        /// <summary>二维码已过期</summary>
        Expired,
        /// <summary>等待扫码</summary>
        WaitingScan,
        /// <summary>已扫码，等待确认</summary>
        WaitingConfirm,
        /// <summary>登录成功</summary>
        Success,
    }

    // code 字段在 Web 与 TV 两套接口间类型不一致（整数/字符串），ToString 对两种 ValueKind 都能取到原文
    private static int ReadCode(JsonElement element)
    {
        return int.Parse(element.ToString( ));
    }

    private static string ReadMessage(JsonElement element)
    {
        return element.TryGetProperty("message", out var m) ? (m.GetString( ) ?? "") : "";
    }

    // 日志中只展示凭据首尾，避免明文泄露
    private static string MaskSecret(string? s)
    {
        return string.IsNullOrEmpty(s) || s.Length <= 8 ? "***" : $"{s[..4]}****{s[^4..]}";
    }

    /// <summary>
    /// 接口失败时响应里没有 data，直接 GetProperty 只会抛出无消息的 KeyNotFoundException
    /// AOT 下 UseSystemResourceKeys 会把它显示成 Arg_KeyNotFound，掩盖真正的错误码
    /// </summary>
    private static JsonElement ReadData(JsonElement root, string what)
    {
        var code = ReadCode(root.GetProperty("code"));
        return code == 0 && root.TryGetProperty("data", out var data)
            ? data
            : throw new InvalidOperationException($"{what}：{code} {ReadMessage(root)}");
    }

    /// <summary>
    /// 扫码登录的通用编排参数：生成二维码、轮询状态、解释状态
    /// Web 与 TV 仅这些环节不同，轮询循环本身完全一致；成功后凭据数据由调用方处置
    /// </summary>
    private record QrLoginPlan(
        Func<CancellationToken, Task<(string Url, string Key)>> Generate,
        Func<string, CancellationToken, Task<JsonElement>> Poll,
        Func<JsonElement, (QrState State, string? Data)> Interpret,
        string ExpiredText);

    // 状态轮询：1 秒间隔；单次失败（网络抖动）重试至多 3 次自愈，超限才抛；成功返回凭据数据，过期返回 null
    private static async Task<string?> RunQrLoginAsync(
        QrLoginPlan plan, Func<string, Task>? showQr, Action<QrState>? onState, CancellationToken token)
    {
        var (url, key) = await plan.Generate(token);
        if (showQr is not null)
        {
            await showQr(url);
        }

        var previous = QrState.WaitingScan;
        var failures = 0;
        while (true)
        {
            await Task.Delay(1000, token);
            JsonElement root;
            try
            {
                root = await plan.Poll(key, token);
                failures = 0;
            }
            catch (OperationCanceledException)
            {
                throw;
            }
            catch (Exception e) when (++failures <= 3)
            {
                LogWarn($"状态轮询失败，{failures} 次重试中：{e.Message}");
                continue;
            }

            var (state, data) = plan.Interpret(root);
            onState?.Invoke(state);
            if (state == QrState.Expired)
            {
                LogColor(plan.ExpiredText);
                return null;
            }

            if (state == QrState.Success)
            {
                return data;
            }

            // 扫码与确认是两个阶段：只在刚进入确认时提示，重复轮询不刷屏
            if (state == QrState.WaitingConfirm && previous != QrState.WaitingConfirm)
            {
                Log("扫码成功，请确认...");
            }

            previous = state;
        }
    }

    // 进程工作目录即用户执行 login 时所在目录，日志给出绝对路径供直接打开
    private static readonly string QrPath = Path.Combine(Environment.CurrentDirectory, "qrcode.png");

    /// <summary>生成二维码 PNG 字节，GUI 显示与 CLI 写入共用。</summary>
    public static byte[] GenerateQrPng(string url)
    {
        using QRCodeGenerator qrGenerator = new( );
        using var qrCodeData = qrGenerator.CreateQrCode(url, QRCodeGenerator.ECCLevel.Q);
        using PngByteQRCode pngByteCode = new(qrCodeData);
        return pngByteCode.GetGraphic(7);
    }

    // CLI 展示：PNG 写入进程工作目录，并向控制台打印 ASCII 二维码
    // 图片写入失败（目录只读等）不阻断登录，只告警
    private static async Task ShowQrCodeCliAsync(string url)
    {
        Log("生成二维码...");
        try
        {
            await File.WriteAllBytesAsync(QrPath, GenerateQrPng(url));
            Log($"二维码图片已保存到 {QrPath}");
        }
        catch (Exception e)
        {
            LogWarn($"二维码图片写入失败，请扫描终端打印的二维码：{e.Message}");
        }

        using QRCodeGenerator qrGenerator = new( );
        using var qrCodeData = qrGenerator.CreateQrCode(url, QRCodeGenerator.ECCLevel.Q);
        using var ascii = new AsciiQRCode(qrCodeData);
        Console.WriteLine(ascii.GetGraphic(1, "█", " ", false));
    }

    // 清理二维码文件；删除失败（文件被占用等）不应掩盖主流程异常
    private static void DeleteQrCode(string path)
    {
        try
        {
            if (File.Exists(path))
            {
                File.Delete(path);
            }
        }
        catch (Exception e)
        {
            LogDebug("清理二维码失败（可忽略）：{0}", e.Message);
        }
    }
}
