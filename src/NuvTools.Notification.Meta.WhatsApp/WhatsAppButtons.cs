namespace NuvTools.Notification.Meta.WhatsApp;


/// <summary>
/// A free-form text followed by buttons the person can tap to answer.
/// </summary>
/// <param name="Body">The text.</param>
/// <param name="Buttons">The buttons, from one to three.</param>
public record WhatsAppButtons(string Body, IReadOnlyList<WhatsAppReplyButton> Buttons) : WhatsAppContent
{
    /// <summary>
    /// Gets the title shown above the text.
    /// </summary>
    public string? Header { get; init; }

    /// <summary>
    /// Gets the small text shown below the body.
    /// </summary>
    public string? Footer { get; init; }
}
