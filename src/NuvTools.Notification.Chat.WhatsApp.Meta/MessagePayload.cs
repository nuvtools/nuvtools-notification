using System.Globalization;
using System.Text.Json.Nodes;

namespace NuvTools.Notification.Chat.WhatsApp.Meta;

/// <summary>
/// Builds the body of <c>POST /{phone-number-id}/messages</c>. A message takes at most one file, whose
/// identifier is only known after the upload.
/// </summary>
internal static class MessagePayload
{
    public static JsonObject Build(ChatMessage message, ChatSender sender, string? uploadedId = null)
    {
        ArgumentNullException.ThrowIfNull(message.To);

        var (type, content) = message.Content switch
        {
            ChatText text => ("text", new JsonObject { ["preview_url"] = text.PreviewUrl, ["body"] = text.Body }),
            ChatTemplate template => ("template", Template(template, uploadedId)),
            ChatButtons buttons => ("interactive", Buttons(buttons)),
            ChatMedia media => (TypeName(media.Type), Media(media, uploadedId)),
            null => throw new ArgumentException("The message has no content.", nameof(message)),
            _ => throw new NotSupportedException($"The content {message.Content.GetType().Name} is not supported by Meta WhatsApp.")
        };

        var payload = new JsonObject
        {
            ["messaging_product"] = "whatsapp",
            ["recipient_type"] = "individual",
            ["type"] = type,
            [type] = content
        };

        if (message.To.PhoneNumber is not null)
            payload["to"] = message.To.PhoneNumber;
        else
            payload["recipient"] = message.To.Id;

        AddText(payload, "messaging_account_id", sender.AccountId);
        AddText(payload, "biz_opaque_callback_data", message.CallbackData);

        if (message.ReplyToMessageId is not null)
            payload["context"] = new JsonObject { ["message_id"] = message.ReplyToMessageId };

        return payload;
    }

    private static JsonObject Template(ChatTemplate template, string? uploadedId)
    {
        if (template.HeaderText is not null && template.HeaderMedia is not null)
            throw new ArgumentException("A template header is either a text or a media, not both.");

        var components = new JsonArray();

        if (template.HeaderText is not null)
            components.Add(Component("header", [Parameter(template.HeaderText)]));

        if (template.HeaderMedia is { } media)
        {
            if (media.Type == ChatMediaType.Audio)
                throw new NotSupportedException("A template header cannot be an audio.");

            var type = TypeName(media.Type);
            components.Add(Component("header", [new JsonObject { ["type"] = type, [type] = Media(media, uploadedId) }]));
        }

        if (template.Body is { Count: > 0 } body)
            components.Add(Component("body", [.. body.Select(Parameter)]));

        foreach (var button in template.Buttons ?? [])
        {
            var (subType, parameter) = button.Type switch
            {
                ChatTemplateButtonType.Reply => ("quick_reply", new JsonObject { ["type"] = "payload", ["payload"] = button.Value }),
                ChatTemplateButtonType.Url => ("url", new JsonObject { ["type"] = "text", ["text"] = button.Value }),
                _ => throw new NotSupportedException($"A template button of type {button.Type} takes no value.")
            };

            var component = Component("button", [parameter]);
            component["sub_type"] = subType;
            component["index"] = button.Index.ToString(CultureInfo.InvariantCulture);
            components.Add(component);
        }

        var json = new JsonObject
        {
            ["name"] = template.Name,
            ["language"] = new JsonObject { ["code"] = template.Language }
        };

        if (components.Count > 0)
            json["components"] = components;

        return json;
    }

    private static JsonObject Buttons(ChatButtons buttons)
    {
        if (buttons.Buttons is not { Count: >= 1 and <= 3 })
            throw new ArgumentException("A message takes from one to three buttons.");

        var json = new JsonObject
        {
            ["type"] = "button",
            ["body"] = new JsonObject { ["text"] = buttons.Body },
            ["action"] = new JsonObject
            {
                ["buttons"] = new JsonArray([.. buttons.Buttons.Select(button => new JsonObject
                {
                    ["type"] = "reply",
                    ["reply"] = new JsonObject { ["id"] = button.Id, ["title"] = button.Title }
                })])
            }
        };

        if (buttons.Header is not null)
            json["header"] = new JsonObject { ["type"] = "text", ["text"] = buttons.Header };

        if (buttons.Footer is not null)
            json["footer"] = new JsonObject { ["text"] = buttons.Footer };

        return json;
    }

    private static JsonObject Media(ChatMedia media, string? uploadedId)
    {
        if (media.Caption is not null && media.Type == ChatMediaType.Audio)
            throw new NotSupportedException("An audio takes no caption.");

        if (media.FileName is not null && media.Type != ChatMediaType.Document)
            throw new NotSupportedException("Only a document takes a file name.");

        var json = new JsonObject();
        AddText(json, "id", media.Id ?? uploadedId);
        AddText(json, "link", media.Link);
        AddText(json, "caption", media.Caption);
        AddText(json, "filename", media.FileName ?? (media.Type == ChatMediaType.Document ? media.File?.FileName : null));
        return json;
    }

    private static JsonObject Parameter(ChatTemplateParameter parameter)
    {
        var json = new JsonObject { ["type"] = "text", ["text"] = parameter.Value };
        AddText(json, "parameter_name", parameter.Name);
        return json;
    }

    private static JsonObject Component(string type, JsonNode[] parameters) =>
        new() { ["type"] = type, ["parameters"] = new JsonArray(parameters) };

    private static string TypeName(ChatMediaType type) => type switch
    {
        ChatMediaType.Image => "image",
        ChatMediaType.Document => "document",
        ChatMediaType.Audio => "audio",
        ChatMediaType.Video => "video",
        _ => throw new ArgumentOutOfRangeException(nameof(type), type, null)
    };

    private static void AddText(JsonObject json, string name, string? value)
    {
        if (value is not null)
            json[name] = value;
    }
}
