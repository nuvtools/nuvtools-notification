using System.Text.Json.Nodes;

namespace NuvTools.Notification.Meta.WhatsApp.CloudApi;

/// <summary>
/// Builds the body of <c>POST /{account-id}/message_templates</c>.
/// </summary>
internal static class TemplatePayload
{
    public static JsonObject Build(WhatsAppTemplateDefinition template)
    {
        WhatsAppTemplateParameter[] examples =
            [.. template.BodyExamples ?? [], .. template.HeaderExample is null ? [] : new[] { template.HeaderExample }];

        var named = examples.Any(example => example.Name is not null);

        if (named && examples.Any(example => example.Name is null))
            throw new ArgumentException("The variables of a template are all named or all numbered.");

        var components = new JsonArray();

        if (template.Header is not null)
        {
            var header = new JsonObject { ["type"] = "HEADER", ["format"] = "TEXT", ["text"] = template.Header };

            if (template.HeaderExample is not null)
                header["example"] = named
                    ? new JsonObject { ["header_text_named_params"] = new JsonArray(Named(template.HeaderExample)) }
                    : new JsonObject { ["header_text"] = new JsonArray(JsonValue.Create(template.HeaderExample.Value)) };

            components.Add(header);
        }

        var body = new JsonObject { ["type"] = "BODY", ["text"] = template.Body };

        if (template.BodyExamples is { Count: > 0 } bodyExamples)
            body["example"] = named
                ? new JsonObject { ["body_text_named_params"] = new JsonArray([.. bodyExamples.Select(Named)]) }
                : new JsonObject { ["body_text"] = new JsonArray(new JsonArray([.. bodyExamples.Select(example => JsonValue.Create(example.Value))])) };

        components.Add(body);

        if (template.Footer is not null)
            components.Add(new JsonObject { ["type"] = "FOOTER", ["text"] = template.Footer });

        if (template.Buttons is { Count: > 0 } buttons)
            components.Add(new JsonObject { ["type"] = "BUTTONS", ["buttons"] = new JsonArray([.. buttons.Select(Button)]) });

        return new JsonObject
        {
            ["name"] = template.Name,
            ["language"] = template.Language,
            ["category"] = template.Category switch
            {
                WhatsAppTemplateCategory.Utility => "UTILITY",
                WhatsAppTemplateCategory.Marketing => "MARKETING",
                _ => throw new ArgumentException($"Unknown template category {template.Category}.")
            },
            ["parameter_format"] = named ? "named" : "positional",
            ["components"] = components
        };
    }

    private static JsonObject Named(WhatsAppTemplateParameter example) =>
        new() { ["param_name"] = example.Name, ["example"] = example.Value };

    private static JsonObject Button(WhatsAppTemplateButton button)
    {
        var json = new JsonObject { ["text"] = button.Text };

        switch (button.Type)
        {
            case WhatsAppTemplateButtonType.QuickReply:
                json["type"] = "QUICK_REPLY";
                break;
            case WhatsAppTemplateButtonType.Url:
                json["type"] = "URL";
                json["url"] = Target(button);
                if (button.TargetExample is not null)
                    json["example"] = new JsonArray(JsonValue.Create(button.TargetExample));
                break;
            case WhatsAppTemplateButtonType.PhoneNumber:
                json["type"] = "PHONE_NUMBER";
                json["phone_number"] = Target(button);
                break;
            default:
                throw new ArgumentException($"Unknown template button type {button.Type}.");
        }

        return json;
    }

    private static string Target(WhatsAppTemplateButton button) =>
        button.Target ?? throw new ArgumentException($"The template button '{button.Text}' needs a target.");
}
