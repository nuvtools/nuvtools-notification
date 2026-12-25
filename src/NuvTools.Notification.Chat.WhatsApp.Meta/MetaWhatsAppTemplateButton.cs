namespace NuvTools.Notification.Chat.WhatsApp.Meta;

/// <summary>
/// A button of a template to be created.
/// </summary>
/// <param name="Type">The kind of button.</param>
/// <param name="Text">The label.</param>
public record MetaWhatsAppTemplateButton(MetaWhatsAppTemplateButtonType Type, string Text)
{
    /// <summary>
    /// Gets the address to open or the phone number to call. A quick reply has none.
    /// </summary>
    public string? Target { get; init; }

    /// <summary>
    /// Gets a full sample address, when <see cref="Target"/> has a variable.
    /// </summary>
    public string? TargetExample { get; init; }
}
