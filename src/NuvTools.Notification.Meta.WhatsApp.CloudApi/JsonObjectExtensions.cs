using System.Globalization;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace NuvTools.Notification.Meta.WhatsApp.CloudApi;

/// <summary>
/// Reads what Meta sends without failing on a missing field or on a number written as text.
/// </summary>
internal static class JsonObjectExtensions
{
    public static string? Text(this JsonObject json, string name) =>
        json[name] is JsonValue value && value.GetValueKind() is JsonValueKind.String or JsonValueKind.Number ? value.ToString() : null;

    public static int? Integer(this JsonObject json, string name) =>
        int.TryParse(json.Text(name), NumberStyles.Integer, CultureInfo.InvariantCulture, out var number) ? number : null;

    public static JsonObject? Object(this JsonObject json, string name) => json[name] as JsonObject;

    public static IEnumerable<JsonObject> Objects(this JsonObject json, string name) =>
        (json[name] as JsonArray)?.OfType<JsonObject>() ?? [];
}
