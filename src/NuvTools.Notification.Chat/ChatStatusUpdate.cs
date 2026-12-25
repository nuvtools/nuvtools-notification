namespace NuvTools.Notification.Chat;

/// <summary>
/// An update of a message the business sent.
/// </summary>
/// <param name="MessageId">The identifier returned when it was sent (<see cref="ChatSendResult.MessageId"/>).</param>
/// <param name="SenderId">The business sender (<see cref="ChatSender.Id"/>).</param>
/// <param name="Status">The status.</param>
/// <param name="Timestamp">When it happened.</param>
public record ChatStatusUpdate(string MessageId, string SenderId, ChatMessageStatus Status, DateTimeOffset Timestamp)
{
    /// <summary>Gets the provider's account of the sender (<see cref="ChatSender.AccountId"/>).</summary>
    public string? AccountId { get; init; }

    /// <summary>Gets the value given in <see cref="ChatMessage.CallbackData"/>.</summary>
    public string? CallbackData { get; init; }

    /// <summary>Gets why the message failed.</summary>
    public IReadOnlyList<ChatError> Errors { get; init; } = [];
}
