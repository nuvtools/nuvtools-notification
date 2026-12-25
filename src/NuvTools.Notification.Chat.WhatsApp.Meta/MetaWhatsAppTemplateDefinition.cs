namespace NuvTools.Notification.Chat.WhatsApp.Meta;

/// <summary>
/// A template to be submitted for approval.
/// </summary>
/// <param name="Name">The name: lowercase letters, digits and underscores.</param>
/// <param name="Language">The language code, such as <c>pt_BR</c>.</param>
/// <param name="Category">The category.</param>
/// <param name="Body">The text, with its variables as <c>{{1}}</c> or <c>{{name}}</c>, never both.</param>
public record MetaWhatsAppTemplateDefinition(string Name, string Language, MetaWhatsAppTemplateCategory Category, string Body)
{
    /// <summary>
    /// Gets a sample for each variable of the body, which the reviewer needs. Never use a real person's data.
    /// </summary>
    public IReadOnlyList<ChatTemplateParameter>? BodyExamples { get; init; }

    /// <summary>
    /// Gets the title shown above the body.
    /// </summary>
    public string? Header { get; init; }

    /// <summary>
    /// Gets a sample for the variable of the header.
    /// </summary>
    public ChatTemplateParameter? HeaderExample { get; init; }

    /// <summary>
    /// Gets the small text shown below the body.
    /// </summary>
    public string? Footer { get; init; }

    /// <summary>
    /// Gets the buttons.
    /// </summary>
    public IReadOnlyList<MetaWhatsAppTemplateButton>? Buttons { get; init; }
}
