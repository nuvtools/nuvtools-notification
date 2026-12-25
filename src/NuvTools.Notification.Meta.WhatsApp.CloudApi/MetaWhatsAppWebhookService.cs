using Microsoft.Extensions.Options;
using NuvTools.Notification.Meta.WhatsApp.CloudApi.Configuration;
using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace NuvTools.Notification.Meta.WhatsApp.CloudApi;

/// <summary>
/// Meta WhatsApp Business Platform implementation of <see cref="IWhatsAppWebhookService"/>.
/// </summary>
internal sealed class MetaWhatsAppWebhookService(IOptions<MetaWhatsAppConfigurationSection> options) : IWhatsAppWebhookService
{
    private const string SignaturePrefix = "sha256=";

    private readonly MetaWhatsAppConfigurationSection _configuration = options.Value;

    /// <inheritdoc/>
    public string? ConfirmSubscription(string? mode, string? verifyToken, string? challenge)
    {
        var expected = MetaGraphClient.Required(_configuration.WebhookVerifyToken, nameof(_configuration.WebhookVerifyToken));

        return mode == "subscribe"
            && CryptographicOperations.FixedTimeEquals(Encoding.UTF8.GetBytes(verifyToken ?? string.Empty), Encoding.UTF8.GetBytes(expected))
                ? challenge
                : null;
    }

    /// <inheritdoc/>
    public bool IsValidRequest(string? signature, ReadOnlySpan<byte> body)
    {
        var secret = MetaGraphClient.Required(_configuration.AppSecret, nameof(_configuration.AppSecret));

        if (signature is null || !signature.StartsWith(SignaturePrefix, StringComparison.Ordinal))
            return false;

        byte[] received;

        try
        {
            received = Convert.FromHexString(signature.AsSpan(SignaturePrefix.Length));
        }
        catch (FormatException)
        {
            return false;
        }

        return CryptographicOperations.FixedTimeEquals(received, HMACSHA256.HashData(Encoding.UTF8.GetBytes(secret), body));
    }

    /// <inheritdoc/>
    public WhatsAppNotification Read(ReadOnlyMemory<byte> body)
    {
        JsonObject? root;

        try
        {
            root = JsonNode.Parse(body.Span) as JsonObject;
        }
        catch (JsonException ex)
        {
            throw new MetaWhatsAppException("The webhook body is not valid JSON.", ex);
        }

        var messages = new List<WhatsAppReceivedMessage>();
        var statuses = new List<WhatsAppStatusUpdate>();
        var templates = new List<WhatsAppTemplateUpdate>();

        foreach (var entry in root?.Objects("entry") ?? [])
        {
            var accountId = entry.Text("id") ?? string.Empty;

            foreach (var change in entry.Objects("changes"))
            {
                if (change.Object("value") is not { } value)
                    continue;

                switch (change.Text("field"))
                {
                    case "messages":
                        var senderId = value.Object("metadata")?.Text("phone_number_id") ?? string.Empty;
                        messages.AddRange(value.Objects("messages").Select(item => Message(item, value, senderId, accountId)).OfType<WhatsAppReceivedMessage>());
                        statuses.AddRange(value.Objects("statuses").Select(item => Status(item, senderId, accountId)).OfType<WhatsAppStatusUpdate>());
                        break;
                    case "message_template_status_update":
                        if (Template(value, accountId) is { } template)
                            templates.Add(template);
                        break;
                }
            }
        }

        return new WhatsAppNotification { Messages = messages, Statuses = statuses, Templates = templates };
    }

    private static WhatsAppReceivedMessage? Message(JsonObject message, JsonObject value, string senderId, string accountId)
    {
        if (message.Text("id") is not string id)
            return null;

        var type = message.Text("type") ?? "unknown";
        var content = message.Object(type);
        var reply = type == "interactive" ? content?.Object(content.Text("type") ?? string.Empty) : null;

        return new WhatsAppReceivedMessage(id, senderId, accountId, Contact(message, value), type, Time(message))
        {
            Text = reply?.Text("title") ?? content?.Text(type switch { "text" => "body", "button" => "text", _ => "caption" }),
            ButtonId = reply?.Text("id") ?? (type == "button" ? content?.Text("payload") : null),
            ReplyToMessageId = message.Object("context")?.Text("id"),
            Media = type is "image" or "document" or "audio" or "video" or "sticker" && content?.Text("id") is string mediaId
                ? new WhatsAppReceivedMedia(mediaId, content.Text("mime_type"), content.Text("filename"))
                : null,
            Errors = Errors(message)
        };
    }

    private static WhatsAppContact Contact(JsonObject message, JsonObject value)
    {
        var phone = message.Text("from");
        var userId = message.Text("from_user_id");

        var contact = value.Objects("contacts").FirstOrDefault(item =>
            (userId is not null && item.Text("user_id") == userId) || (phone is not null && item.Text("wa_id") == phone));

        return new WhatsAppContact
        {
            PhoneNumber = string.IsNullOrEmpty(phone) ? null : $"+{phone.TrimStart('+')}",
            UserId = userId ?? contact?.Text("user_id"),
            Name = contact?.Object("profile")?.Text("name")
        };
    }

    private static WhatsAppStatusUpdate? Status(JsonObject status, string senderId, string accountId) =>
        status.Text("id") is not string id ? null : new WhatsAppStatusUpdate(id, senderId, accountId, status.Text("status") switch
        {
            "sent" => WhatsAppMessageStatus.Sent,
            "delivered" => WhatsAppMessageStatus.Delivered,
            "read" => WhatsAppMessageStatus.Read,
            "played" => WhatsAppMessageStatus.Played,
            "failed" => WhatsAppMessageStatus.Failed,
            _ => WhatsAppMessageStatus.Unknown
        }, Time(status))
        {
            CallbackData = status.Text("biz_opaque_callback_data"),
            Errors = Errors(status)
        };

    private static WhatsAppTemplateUpdate? Template(JsonObject value, string accountId) =>
        value.Text("message_template_id") is not string id ? null : new WhatsAppTemplateUpdate(
            id,
            accountId,
            value.Text("message_template_name") ?? string.Empty,
            value.Text("message_template_language") ?? string.Empty,
            value.Text("event") ?? string.Empty,
            value.Text("reason") is "NONE" ? null : value.Text("reason"));

    private static List<WhatsAppError> Errors(JsonObject item) =>
        [.. item.Objects("errors").Select(error => new WhatsAppError(
            error.Integer("code") ?? 0, error.Text("title"), error.Object("error_data")?.Text("details")))];

    private static DateTimeOffset Time(JsonObject item) =>
        long.TryParse(item.Text("timestamp"), NumberStyles.Integer, CultureInfo.InvariantCulture, out var seconds)
            ? DateTimeOffset.FromUnixTimeSeconds(seconds)
            : default;
}
