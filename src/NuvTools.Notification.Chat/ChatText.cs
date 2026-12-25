namespace NuvTools.Notification.Chat;

/// <summary>
/// A free-form text.
/// </summary>
/// <param name="Body">The text.</param>
public record ChatText(string Body) : ChatContent
{
    /// <summary>
    /// Gets whether the first link of the text shows a preview.
    /// </summary>
    public bool PreviewUrl { get; init; }
}
