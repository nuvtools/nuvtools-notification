namespace NuvTools.Notification.Meta.WhatsApp;


/// <summary>
/// Represents a WhatsApp message to be sent through a provider.
/// </summary>
/// <param name="To">Who receives the message.</param>
/// <param name="Content">
/// What is sent. Outside the 24 hours after the person's last message, only a
/// <see cref="WhatsAppTemplate"/> is delivered.
/// </param>
public record WhatsAppMessage(WhatsAppRecipient To, WhatsAppContent Content)
{
    /// <summary>
    /// Gets the number the message is sent from. If not set, the configured sender is used.
    /// </summary>
    public WhatsAppSender? From { get; init; }

    /// <summary>
    /// Gets the identifier of the message this one answers, shown quoted above it.
    /// </summary>
    public string? ReplyToMessageId { get; init; }

    /// <summary>
    /// Gets a value returned in every <see cref="WhatsAppStatusUpdate"/> of the message, to find what it
    /// refers to. The provider stores it, so never put personal data here.
    /// </summary>
    public string? CallbackData { get; init; }
}
