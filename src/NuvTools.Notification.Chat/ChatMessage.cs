namespace NuvTools.Notification.Chat;

/// <summary>
/// Represents a chat message to be sent through a provider.
/// </summary>
/// <param name="To">Who receives the message.</param>
/// <param name="Content">What is sent.</param>
public record ChatMessage(ChatRecipient To, ChatContent Content)
{
    /// <summary>
    /// Gets the business sender of the message. If not set, the configured one is used.
    /// </summary>
    public ChatSender? From { get; init; }

    /// <summary>
    /// Gets the identifier of the message this one answers.
    /// </summary>
    public string? ReplyToMessageId { get; init; }

    /// <summary>
    /// Gets a value returned in every <see cref="ChatStatusUpdate"/> of the message, to find what it
    /// refers to. The provider stores it, so never put personal data here.
    /// </summary>
    public string? CallbackData { get; init; }
}
