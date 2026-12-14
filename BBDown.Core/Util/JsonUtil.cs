using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text.Json;

namespace BBDown.Core.Util;

// 结构化的 JSON 判定，替代在已解析过的 JSON 字符串上再做全文 Contains
internal static class JsonUtil
{
    // 标量读取的统一入口：属性缺失、父节点非对象、类型不符一律给零值（空串 / 0 / false）而不抛。
    // TryGetInt64 在 ValueKind 非 Number 时抛而不是返回 false，故先判类型再取值
    public static string ReadStr(JsonElement parent, string name)
    {
        return parent.ValueKind == JsonValueKind.Object
               && parent.TryGetProperty(name, out var value)
               && value.ValueKind == JsonValueKind.String
            ? value.GetString( ) ?? ""
            : "";
    }

    // 服务端对同一字段可能给字符串也可能给数字（如 aid / mid），两种都按原样取文本
    public static string ReadText(JsonElement parent, string name)
    {
        return parent.ValueKind == JsonValueKind.Object
               && parent.TryGetProperty(name, out var value)
               && value.ValueKind is JsonValueKind.String or JsonValueKind.Number
            ? value.ToString( )
            : "";
    }

    // 数字与数字串都接受（接口两种形式都出现过），其余给零值
    public static long ReadLong(JsonElement value)
    {
        return value.ValueKind switch
        {
            JsonValueKind.Number => value.TryGetInt64(out var number) ? number : 0,
            JsonValueKind.String => long.TryParse(value.GetString( ), NumberStyles.Integer, CultureInfo.InvariantCulture, out var parsed) ? parsed : 0,
            _ => 0,
        };
    }

    public static long ReadLong(JsonElement parent, string name)
    {
        return parent.ValueKind == JsonValueKind.Object && parent.TryGetProperty(name, out var value)
            ? ReadLong(value)
            : 0;
    }

    public static double ReadDouble(JsonElement value)
    {
        return value.ValueKind switch
        {
            JsonValueKind.Number => value.TryGetDouble(out var number) ? number : 0,
            JsonValueKind.String => double.TryParse(value.GetString( ), NumberStyles.Float, CultureInfo.InvariantCulture, out var parsed) ? parsed : 0,
            _ => 0,
        };
    }

    public static bool ReadBool(JsonElement parent, string name)
    {
        return parent.ValueKind == JsonValueKind.Object
               && parent.TryGetProperty(name, out var value)
               && value.ValueKind == JsonValueKind.True;
    }

    public static bool HasObject(JsonElement parent, string name)
    {
        return parent.ValueKind == JsonValueKind.Object
               && parent.TryGetProperty(name, out var child)
               && child.ValueKind == JsonValueKind.Object;
    }

    /// <summary>
    /// 安全下钻：TryGetProperty 对非 Object 元素（如属性值为 null）抛 InvalidOperationException，只在属性缺失时返回 false
    /// 此包装先验父节点为 Object、目标属性为 Object，缺失或类型不符一律 false，供解析链下钻使用
    /// </summary>
    public static bool TryGetObject(JsonElement parent, string name, out JsonElement value)
    {
        if (parent.ValueKind == JsonValueKind.Object && parent.TryGetProperty(name, out value))
        {
            return value.ValueKind == JsonValueKind.Object;
        }

        value = default;
        return false;
    }

    public static bool TryGetArray(JsonElement parent, string name, out JsonElement array)
    {
        if (parent.ValueKind == JsonValueKind.Object
            && parent.TryGetProperty(name, out var child)
            && child.ValueKind == JsonValueKind.Array)
        {
            array = child;
            return true;
        }

        array = default;
        return false;
    }

    // 非数组 (含 default(JsonElement)) 时给空序列，免去调用方到处判 ValueKind
    public static IEnumerable<JsonElement> EnumerateArrayOrEmpty(JsonElement element)
    {
        return element.ValueKind == JsonValueKind.Array ? element.EnumerateArray( ) : [];
    }

    // 逐级下钻取数组; 路径中断或末端不是数组时返回 null, 让调用方区分"没有这段"与"有但为空"
    public static List<JsonElement>? ArrayAtPath(JsonElement parent, params string[] path)
    {
        var node = parent;
        foreach (var name in path)
        {
            if (node.ValueKind != JsonValueKind.Object || !node.TryGetProperty(name, out var child))
            {
                return null;
            }

            node = child;
        }

        return node.ValueKind == JsonValueKind.Array ? [.. node.EnumerateArray( )] : null;
    }

    // dimension 字段在部分条目上缺失，取不到时给空串而不是抛 KeyNotFoundException
    public static string ReadDimension(JsonElement parent)
    {
        if (parent.ValueKind != JsonValueKind.Object
            || !parent.TryGetProperty("dimension", out var dimension)
            || dimension.ValueKind != JsonValueKind.Object
            || !dimension.TryGetProperty("width", out var width)
            || !dimension.TryGetProperty("height", out var height))
        {
            return "";
        }

        return $"{width}x{height}";
    }

    // 番剧 (pgc season) 的 duration 以毫秒计，而 UGC pages 与课程 pugv 的同名字段已是秒; 调用方统一按秒存放故在此换算
    // TryGetInt64 遇到非 Number 的 ValueKind 会抛而不是返回 false, 需先判类型; 取不到时给 0 而不是抛
    public static int ReadDurationSeconds(JsonElement parent)
    {
        return parent.ValueKind == JsonValueKind.Object
               && parent.TryGetProperty("duration", out var duration)
               && duration.ValueKind == JsonValueKind.Number
               && duration.TryGetInt64(out var milliseconds)
            ? (int) Math.Round(milliseconds / 1000.0)
            : 0;
    }

    // 部分错误码的 message 各端写法不一，统一换成可执行的提示；新增条目加到表里即可
    private static readonly Dictionary<int, string> ActionableApiMessages = new( )
    {
        [62012] = "稿件仅 UP 主自己可见，需要登录 UP 主本人的账号",
    };

    // B 站接口统一的外层 code/message
    public static (int Code, string Message) ReadApiError(JsonElement root)
    {
        var code = root.ValueKind == JsonValueKind.Object
                   && root.TryGetProperty("code", out var codeElem)
                   && codeElem.ValueKind == JsonValueKind.Number
            ? codeElem.GetInt32( )
            : 0;
        var message = root.ValueKind == JsonValueKind.Object
                      && root.TryGetProperty("message", out var msgElem)
                      && msgElem.ValueKind == JsonValueKind.String
            ? SanitizeServerText(msgElem.GetString( )!)
            : "未知错误";
        if (ActionableApiMessages.TryGetValue(code, out var actionable))
        {
            message = actionable;
        }

        return (code, message);
    }

    // 接口 message 对端可控：ANSI 转义 / CRLF 等控制字符经异常消息进入日志可伪造日志行，统一替换为空格
    private static string SanitizeServerText(string text)
    {
        var chars = text.ToCharArray( );
        for (var i = 0; i < chars.Length; i++)
        {
            if (chars[i] is < (char) 32 or (char) 127)
            {
                chars[i] = ' ';
            }
        }

        return new string(chars);
    }

    // 接口失败时 data 缺失或为 null，直接 GetProperty("data") 只会抛出不含 code/message 的 KeyNotFoundException
    public static JsonElement GetApiData(JsonElement root, string label, string dataName = "data")
    {
        if (root.ValueKind == JsonValueKind.Object
            && root.TryGetProperty(dataName, out var data)
            && data.ValueKind is JsonValueKind.Object or JsonValueKind.Array)
        {
            return data;
        }

        var (code, message) = ReadApiError(root);
        throw new ApiException(code, $"获取{label}失败 (code={code})：{message}");
    }

    // 番剧接口用 episodes[].Id 标识分集。原实现把整棵子树 ToString 后找 "/ep{id}"
    // ep123 会被 ep1234 的链接误命中
    public static bool ContainsEpisode(JsonElement episodes, string epId)
    {
        return episodes.ValueKind == JsonValueKind.Array
               && episodes.EnumerateArray( ).Any(ep =>
                   ep.ValueKind == JsonValueKind.Object
                   && ep.TryGetProperty("id", out var id)
                   && id.ToString( ) == epId);
    }
}
