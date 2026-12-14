using System;
using System.Collections.Generic;
using System.Collections.Specialized;
using System.Linq;
using System.Text;

namespace BBDown.Core.Auth;

public static partial class Login
{
    /// <summary>
    /// 当前时间戳；`bflag` 为 `true` 取秒，否则取毫秒
    /// </summary>
    /// <param name="bflag">`true` 取 Unix 秒</param>
    public static string GetTimeStamp(bool bflag)
    {
        var ts = DateTimeOffset.Now;
        return (bflag ? ts.ToUnixTimeSeconds( ) : ts.ToUnixTimeMilliseconds( )).ToString( );
    }

    // https://stackoverflow.com/questions/1344221/how-can-i-generate-random-alphanumeric-strings
    /// <summary>
    /// 生成指定长度的随机字母数字串
    /// </summary>
    /// <param name="length">长度</param>
    public static string GetRandomString(int length)
    {
        const string Chars = "ABCDEFGHJKLMNPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz_0123456789";
        return new string([.. Enumerable.Repeat(Chars, length).Select(s => s[Random.Shared.Next(s.Length)])]);
    }

    // 手写拼接：走 encodeURIComponent 语义而非 form-urlencoded。
    // HttpUtility.UrlEncode 的规则不同（空格编成 +、十六进制小写、* 与 ~ 的处理相反），
    // System.Net.WebUtility.UrlEncode 同样如此，故不能替换
    /// <summary>
    /// 按 encodeURIComponent 规则拼接查询串
    /// </summary>
    /// <param name="nameValueCollection">参数表</param>
    public static string ToQueryString(NameValueCollection nameValueCollection)
    {
        var builder = new StringBuilder( );
        foreach (var key in nameValueCollection.AllKeys)
        {
            if (builder.Length > 0)
            {
                builder.Append('&');
            }

            builder.Append(Uri.EscapeDataString(key!)).Append('=').Append(Uri.EscapeDataString(nameValueCollection[key]!));
        }

        return builder.ToString( );
    }

    /// <summary>
    /// 把键值集合转为字典
    /// </summary>
    /// <param name="nameValueCollection">参数表</param>
    public static Dictionary<string, string> ToDictionary(this NameValueCollection nameValueCollection)
    {
        Dictionary<string, string> dict = [];
        foreach (var key in nameValueCollection.AllKeys)
        {
            dict[key!] = nameValueCollection[key]!;
        }

        return dict;
    }
}
