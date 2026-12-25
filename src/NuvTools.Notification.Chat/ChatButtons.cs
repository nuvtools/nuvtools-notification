namespace NuvTools.Notification.Chat;

/// <summary>
/// A free-form text followed by buttons the person can tap to answer.
/// </summary>
/// <param name="Body">The text.</param>
/// <param name="Buttons">The buttons. How many fit depends on the channel.</param>
public record ChatButtons(string Body, IReadOnlyList<ChatButton> Buttons) : ChatContent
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
