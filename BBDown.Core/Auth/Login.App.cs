using System;
using System.Collections.Specialized;
using System.Net.Http;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;

using BBDown.Core.Util;

using static BBDown.Core.Logger;

namespace BBDown.Core.Auth;

/// <summary>
/// 扫码登录：WEB / TV / APP 三通道，凭据写入 `BBDown.data`
/// </summary>
public static partial class Login
{
    /// <summary>TV 扫码登录：生成二维码后回调 showQr，成功后返回 access_token（不写入）；过期返回 null。</summary>
    public static Task<string?> TvCredentialAsync(
        Func<string, Task>? showQr = null, Action<QrState>? onState = null, CancellationToken token = default)
    {
        return LoginWithAppKey(BiliApi.TvAppKey, "android_tv_yst", BiliApi.TvAppSecret, showQr, onState, token);
    }

    /// <summary>APP 扫码登录：生成二维码后回调 showQr，成功后返回 access_token（不写入）；过期返回 null。</summary>
    public static Task<string?> AppCredentialAsync(
        Func<string, Task>? showQr = null, Action<QrState>? onState = null, CancellationToken token = default)
    {
        return LoginWithAppKey(BiliApi.PhoneAppKey, "android", BiliApi.PhoneAppSecret, showQr, onState, token);
    }

    /// <summary>
    /// TV 扫码登录并保存凭据，返回退出码；取消或过期返回 `1`
    /// </summary>
    /// <param name="token">取消令牌</param>
    public static async Task<int> TV(CancellationToken token = default)
    {
        try
        {
            var accessToken = await TvCredentialAsync(showQr: ShowQrCodeCliAsync, token: token);
            if (accessToken is null)
            {
                return 1;
            }

            Log($"登录成功：AccessToken={MaskSecret(accessToken)}");
            await CredentialStore.SaveTvToken(accessToken, issueTs: DateTimeOffset.UtcNow.ToUnixTimeSeconds( ));
            return 0;
        }
        catch (Exception e)
        {
            LogError(e.Message);
            return 1;
        }
        finally
        {
            DeleteQrCode(QrPath);
        }
    }

    /// <summary>
    /// APP 扫码登录并保存凭据，返回退出码；取消或过期返回 `1`
    /// </summary>
    /// <param name="token">取消令牌</param>
    public static async Task<int> App(CancellationToken token = default)
    {
        try
        {
            var accessToken = await AppCredentialAsync(showQr: ShowQrCodeCliAsync, token: token);
            if (accessToken is null)
            {
                return 1;
            }

            Log($"登录成功：AccessToken={MaskSecret(accessToken)}");
            await CredentialStore.SaveAppToken(accessToken, issueTs: DateTimeOffset.UtcNow.ToUnixTimeSeconds( ));
            return 0;
        }
        catch (Exception e)
        {
            LogError(e.Message);
            return 1;
        }
        finally
        {
            DeleteQrCode(QrPath);
        }
    }

    /// <summary>
    /// 解析 TV 扫码轮询响应，返回状态与 access_token
    /// </summary>
    /// <param name="root">轮询响应 JSON</param>
    public static (QrState State, string? Data) InterpretTv(JsonElement root)
    {
        var state = ReadCode(root.GetProperty("code")) switch
        {
            0 => QrState.Success,
            86038 => QrState.Expired,
            86039 => QrState.WaitingScan,
            86090 => QrState.WaitingConfirm,
            var code => throw new InvalidOperationException($"扫码登录失败：{code} {ReadMessage(root)}")
        };
        return (state, state == QrState.Success ? root.GetProperty("data").GetProperty("access_token").GetString( ) : null);
    }

    /// <summary>
    /// 参数按 key 字典序排列，签名要求如此，新增字段须保持顺序
    /// </summary>
    private static NameValueCollection NewLoginParams(string appKey, string mobiApp)
    {
        NameValueCollection paras = [];
        var now = DateTime.Now;
        var deviceId = GetRandomString(20);
        var buvid = GetRandomString(37);
        var fingerprint = $"{now:yyyyMMddHHmmssfff}{GetRandomString(45)}";
        paras.Add("appkey", appKey);
        paras.Add("auth_code", "");
        paras.Add("bili_local_id", deviceId);
        paras.Add("build", "102801");
        paras.Add("buvid", buvid);
        paras.Add("channel", "master");
        paras.Add("device", "OnePlus");
        paras.Add("device_id", deviceId);
        paras.Add("device_name", "OnePlus7TPro");
        paras.Add("device_platform", "Android10OnePlusHD1910");
        paras.Add("fingerprint", fingerprint);
        paras.Add("guid", buvid);
        paras.Add("local_fingerprint", fingerprint);
        paras.Add("local_id", buvid);
        paras.Add("mobi_app", mobiApp);
        paras.Add("networkstate", "wifi");
        paras.Add("platform", "android");
        paras.Add("sys_ver", "29");
        paras.Add("ts", GetTimeStamp(true));

        return paras;
    }

    /// <summary>
    /// 签名覆盖除 sign 外的全部参数，任何参数变动后都必须重新签名；旧 sign 残留在待签串里会让服务端返回 -3 签名错误
    /// </summary>
    private static void ApplySign(NameValueCollection parms, string secret)
    {
        parms.Remove("sign");
        parms.Add("sign", SignUtil.AppSign(ToQueryString(parms), secret));
    }

    // 纯扫码流程：生成二维码、轮询、解释状态，成功后返回 access_token；写入由各自入口负责
    // 此处直接使用 AppHttpClient 而不经凭据门：登录前不存在任何凭据，无从泄露
    // 未来若登录流程需要在请求中携带凭据，必须改走 HttpTransfer.SendTrustGatedAsync
    private static async Task<string?> LoginWithAppKey(
        string appKey, string mobiApp, string appSecret,
        Func<string, Task>? showQr, Action<QrState>? onState, CancellationToken token)
    {
        NameValueCollection? tvParms = null;
        return await RunQrLoginAsync(new QrLoginPlan(
            Generate: async cancellationToken =>
            {
                Log("获取登录地址...");
                Uri loginUrl = new(BiliApi.TvQrCodeAuth);
                var parms = NewLoginParams(appKey, mobiApp);
                ApplySign(parms, appSecret);
                using var loginContent = new FormUrlEncodedContent(parms.ToDictionary( ));
                using var loginRequest = new HttpRequestMessage(HttpMethod.Post, loginUrl) { Content = loginContent };
                loginRequest.Headers.TryAddWithoutValidation("User-Agent", BiliHeaders.UserAgent);
                using var response = await HTTPUtil.AppHttpClient.SendAsync(loginRequest, cancellationToken);
                using var doc = JsonDocument.Parse(await HttpTransfer.ReadBodyBytesAsync(response.Content, cancellationToken));
                var data = ReadData(doc.RootElement, "获取登录二维码失败");
                var url = data.GetProperty("url").GetString( )!;
                var authCode = data.GetProperty("auth_code").GetString( )!;
                parms.Set("auth_code", authCode);
                parms.Set("ts", GetTimeStamp(true));
                ApplySign(parms, appSecret);
                tvParms = parms;
                return (url, authCode);
            },
            Poll: async (_, cancellationToken) =>
            {
                Uri pollUrl = new(BiliApi.TvQrCodePoll);
                using var pollContent = new FormUrlEncodedContent(tvParms!.ToDictionary( ));
                using var pollRequest = new HttpRequestMessage(HttpMethod.Post, pollUrl) { Content = pollContent };
                pollRequest.Headers.TryAddWithoutValidation("User-Agent", BiliHeaders.UserAgent);
                using var response = await HTTPUtil.AppHttpClient.SendAsync(pollRequest, cancellationToken);
                using var doc = JsonDocument.Parse(await HttpTransfer.ReadBodyBytesAsync(response.Content, cancellationToken));
                return doc.RootElement.Clone( );
            },
            Interpret: InterpretTv,
            ExpiredText: "二维码已过期，请重新登录。"), showQr, onState, token);
    }
}
