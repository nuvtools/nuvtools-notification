namespace NuvTools.Notification.Meta.WhatsApp;


/// <summary>
/// A message built from an approved template.
/// </summary>
/// <param name="Name">The name of the template.</param>
/// <param name="Language">The language code of the template, such as <c>pt_BR</c>.</param>
public record WhatsAppTemplate(string Name, string Language) : WhatsAppContent
{
    /// <summary>
    /// Gets the values of the variables of the body, in order.
    /// </summary>
    public IReadOnlyList<WhatsAppTemplateParameter>? Body { get; init; }

    /// <summary>
    /// Gets the value of the variable of a text header.
    /// </summary>
    public WhatsAppTemplateParameter? HeaderText { get; init; }

    /// <summary>
    /// Gets the file of a media header.
    /// </summary>
    public WhatsAppMedia? HeaderMedia { get; init; }

    /// <summary>
    /// Gets the values of the buttons that take one.
    /// </summary>
    public IReadOnlyList<WhatsAppTemplateButtonValue>? Buttons { get; init; }
}
