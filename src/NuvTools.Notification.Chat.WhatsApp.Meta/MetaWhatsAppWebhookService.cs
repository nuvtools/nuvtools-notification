using Microsoft.Extensions.Options;
using NuvTools.Notification.Chat.WhatsApp.Meta.Configuration;
using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace NuvTools.Notification.Chat.WhatsApp.Meta;

/// <summary>
/// Meta WhatsApp Business Platform implementation of <see cref="IChatWebhookService"/>.
/// </summary>
internal sealed class MetaWhatsAppWebhookService(IOptions<MetaWhatsAppConfigurationSection> options) : IChatWebhookService
{
    private const string SignaturePrefix = "sha256=";

    private readonly MetaWhatsAppConfigurationSection _configuration = options.Value;

    /// <inheritdoc/>
    public string Channel => MetaWhatsAppService.ChannelName;

    /// <inheritdoc/>
    public Task<ChatWebhookResult> ReceiveAsync(ChatWebhookRequest request, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        // A GET is made once, to confirm the address. Everything else is a signed notification.
        if (string.Equals(request.Method, "GET", StringComparison.OrdinalIgnoreCase))
            return Task.FromResult(Confirm(request));

        return Task.FromResult(IsSigned(request.Header("X-Hub-Signature-256"), request.Body.Span)
            ? new ChatWebhookResult { IsAccepted = true, Notification = Read(request.Body.Span) }
            : ChatWebhookResult.Refused);
    }

    private ChatWebhookResult Confirm(ChatWebhookRequest request)
    {
        var expected = MetaGraphClient.Required(_configuration.WebhookVerifyToken, nameof(_configuration.WebhookVerifyToken));
        var received = request.Query.GetValueOrDefault("hub.verify_token") ?? string.Empty;

        return request.Query.GetValueOrDefault("hub.mode") == "subscribe"
            && CryptographicOperations.FixedTimeEquals(Encoding.UTF8.GetBytes(received), Encoding.UTF8.GetBytes(expected))
                ? new ChatWebhookResult { IsAccepted = true, Answer = request.Query.GetValueOrDefault("hub.challenge") }
                : ChatWebhookResult.Refused;
    }

    private bool IsSigned(string? signature, ReadOnlySpan<byte> body)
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

    private static MetaWhatsAppNotification Read(ReadOnlySpan<byte> body)
    {
        JsonObject? root;

        try
        {
            root = JsonNode.Parse(body) as JsonObject;
        }
        catch (JsonException ex)
        {
            throw new MetaWhatsAppException("The webhook body is not valid JSON.", ex);
        }

        var messages = new List<ChatReceivedMessage>();
        var statuses = new List<ChatStatusUpdate>();
        var templates = new List<MetaWhatsAppTemplateUpdate>();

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
                        messages.AddRange(value.Objects("messages").Select(item => Message(item, value, senderId, accountId)).OfType<ChatReceivedMessage>());
                        statuses.AddRange(value.Objects("statuses").Select(item => Status(item, senderId, accountId)).OfType<ChatStatusUpdate>());
                        break;
                    case "message_template_status_update":
                        if (Template(value, accountId) is { } template)
                            templates.Add(template);
                        break;
                }
            }
        }

        return new MetaWhatsAppNotification { Messages = messages, Statuses = statuses, Templates = templates };
    }

    private static ChatReceivedMessage? Message(JsonObject message, JsonObject value, string senderId, string accountId)
    {
        if (message.Text("id") is not string id)
            return null;

        var type = message.Text("type") ?? "unknown";
        var content = message.Object(type);
        var reply = type == "interactive" ? content?.Object(content.Text("type") ?? string.Empty) : null;

        return new ChatReceivedMessage(id, senderId, Contact(message, value), type, Time(message))
        {
            AccountId = accountId,
            Text = reply?.Text("title") ?? content?.Text(type switch { "text" => "body", "button" => "text", _ => "caption" }),
            ButtonId = reply?.Text("id") ?? (type == "button" ? content?.Text("payload") : null),
            ReplyToMessageId = message.Object("context")?.Text("id"),
            Files = type is "image" or "document" or "audio" or "video" or "sticker" && content?.Text("id") is string mediaId
                ? [new ChatReceivedFile(mediaId, content.Text("mime_type"), content.Text("filename"))]
                : [],
            Errors = Errors(message)
        };
    }

    private static ChatContact Contact(JsonObject message, JsonObject value)
    {
        var phone = message.Text("from");
        var userId = message.Text("from_user_id");

        var contact = value.Objects("contacts").FirstOrDefault(item =>
            (userId is not null && item.Text("user_id") == userId) || (phone is not null && item.Text("wa_id") == phone));

        return new ChatContact
        {
            PhoneNumber = string.IsNullOrEmpty(phone) ? null : $"+{phone.TrimStart('+')}",
            Id = userId ?? contact?.Text("user_id"),
            Name = contact?.Object("profile")?.Text("name")
        };
    }

    private static ChatStatusUpdate? Status(JsonObject status, string senderId, string accountId) =>
        status.Text("id") is not string id ? null : new ChatStatusUpdate(id, senderId, status.Text("status") switch
        {
            "sent" => ChatMessageStatus.Sent,
            "delivered" => ChatMessageStatus.Delivered,
            "read" => ChatMessageStatus.Read,
            "played" => ChatMessageStatus.Played,
            "failed" => ChatMessageStatus.Failed,
            _ => ChatMessageStatus.Unknown
        }, Time(status))
        {
            AccountId = accountId,
            CallbackData = status.Text("biz_opaque_callback_data"),
            Errors = Errors(status)
        };

    private static MetaWhatsAppTemplateUpdate? Template(JsonObject value, string accountId) =>
        value.Text("message_template_id") is not string id ? null : new MetaWhatsAppTemplateUpdate(
            id,
            accountId,
            value.Text("message_template_name") ?? string.Empty,
            value.Text("message_template_language") ?? string.Empty,
            value.Text("event") ?? string.Empty,
            value.Text("reason") is "NONE" ? null : value.Text("reason"));

    private static List<ChatError> Errors(JsonObject item) =>
        [.. item.Objects("errors").Select(error => new ChatError(
            error.Text("code"), error.Text("title"), error.Object("error_data")?.Text("details")))];

    private static DateTimeOffset Time(JsonObject item) =>
        long.TryParse(item.Text("timestamp"), NumberStyles.Integer, CultureInfo.InvariantCulture, out var seconds)
            ? DateTimeOffset.FromUnixTimeSeconds(seconds)
            : default;
}
