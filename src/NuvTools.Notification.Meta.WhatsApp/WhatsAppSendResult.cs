namespace NuvTools.Notification.Meta.WhatsApp;


/// <summary>
/// Represents the result of a WhatsApp send operation.
/// </summary>
/// <param name="MessageId">The provider's identifier of the message, repeated in each of its status updates.</param>
/// <param name="Status">The initial status, when the provider informs one.</param>
public record WhatsAppSendResult(string MessageId, string? Status = null);
