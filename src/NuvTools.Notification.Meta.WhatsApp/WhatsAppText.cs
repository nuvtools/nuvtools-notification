namespace NuvTools.Notification.Meta.WhatsApp;


/// <summary>
/// A free-form text.
/// </summary>
/// <param name="Body">The text.</param>
public record WhatsAppText(string Body) : WhatsAppContent
{
    /// <summary>
    /// Gets whether the first link of the text shows a preview.
    /// </summary>
    public bool PreviewUrl { get; init; }
}
