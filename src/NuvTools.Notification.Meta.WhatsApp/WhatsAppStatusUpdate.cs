namespace NuvTools.Notification.Meta.WhatsApp;


/// <summary>
/// An update of a message the business sent.
/// </summary>
/// <param name="MessageId">The identifier returned when it was sent (<see cref="WhatsAppSendResult.MessageId"/>).</param>
/// <param name="SenderId">The business number that sent it (<see cref="WhatsAppSender.Id"/>).</param>
/// <param name="AccountId">The account that owns the number (<see cref="WhatsAppAccount.Id"/>).</param>
/// <param name="Status">The status.</param>
/// <param name="Timestamp">When it happened.</param>
public record WhatsAppStatusUpdate(string MessageId, string SenderId, string AccountId, WhatsAppMessageStatus Status, DateTimeOffset Timestamp)
{
    /// <summary>Gets the value given in <see cref="WhatsAppMessage.CallbackData"/>.</summary>
    public string? CallbackData { get; init; }

    /// <summary>Gets why the message failed.</summary>
    public IReadOnlyList<WhatsAppError> Errors { get; init; } = [];
}
