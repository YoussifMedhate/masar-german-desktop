using System.Globalization;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace Masar.Core;

/// <summary>
/// Small readers over System.Text.Json nodes, so the ported parsers can be a
/// line-for-line copy of the Android app's dynamic map access.
/// </summary>
public static class Js
{
    public static JsonObject? Obj(JsonNode? node) => node as JsonObject;

    public static JsonArray? Arr(JsonNode? node) => node as JsonArray;

    public static JsonArray Arr(JsonObject? obj, string key) => obj?[key] as JsonArray ?? new JsonArray();

    public static string S(JsonNode? node)
    {
        if (node is null) return string.Empty;
        if (node is JsonValue value)
        {
            if (value.TryGetValue<string>(out var text)) return text;
            if (value.TryGetValue<double>(out var number))
                return number == Math.Floor(number) && Math.Abs(number) < 1e15
                    ? ((long)number).ToString(CultureInfo.InvariantCulture)
                    : number.ToString("R", CultureInfo.InvariantCulture);
            if (value.TryGetValue<bool>(out var flag)) return flag ? "true" : "false";
        }
        return node.ToJsonString().Trim('"');
    }

    public static string S(JsonObject? obj, string key) => S(obj?[key]);

    public static string? SN(JsonObject? obj, string key)
    {
        var node = obj?[key];
        if (node is null) return null;
        var text = S(node);
        return text.Length == 0 ? null : text;
    }

    public static int I(JsonNode? node, int fallback = 0)
    {
        if (node is JsonValue value)
        {
            if (value.TryGetValue<double>(out var number)) return (int)Math.Round(number);
            if (value.TryGetValue<string>(out var text) && int.TryParse(text, NumberStyles.Any, CultureInfo.InvariantCulture, out var parsed))
                return parsed;
        }
        return fallback;
    }

    public static int I(JsonObject? obj, string key, int fallback = 0) => I(obj?[key], fallback);

    public static double D(JsonNode? node, double fallback = 0)
    {
        if (node is JsonValue value)
        {
            if (value.TryGetValue<double>(out var number)) return number;
            if (value.TryGetValue<string>(out var text) && double.TryParse(text, NumberStyles.Any, CultureInfo.InvariantCulture, out var parsed))
                return parsed;
        }
        return fallback;
    }

    public static double D(JsonObject? obj, string key, double fallback = 0) => D(obj?[key], fallback);

    public static bool B(JsonObject? obj, string key) => obj?[key] is JsonValue v && v.TryGetValue<bool>(out var flag) && flag;

    public static DateTime? Date(JsonNode? node)
    {
        var text = S(node);
        if (string.IsNullOrWhiteSpace(text)) return null;
        return DateTime.TryParse(text, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out var at)
            ? at
            : null;
    }

    public static DateTime DateOr(JsonNode? node, DateTime fallback) => Date(node) ?? fallback;

    public static DateTime DateOr(JsonObject? obj, string key, DateTime fallback) => DateOr(obj?[key], fallback);

    public static string Iso(DateTime at) => at.ToString("yyyy-MM-ddTHH:mm:ss.fff", CultureInfo.InvariantCulture);

    public static JsonObject Parse(string raw) =>
        JsonNode.Parse(raw) as JsonObject ?? throw new FormatException("مش ملف صالح");
}
