namespace NuvTools.Notification.Sms;

/// <summary>
/// Represents the result of an SMS send operation.
/// </summary>
/// <param name="MessageId">The unique identifier assigned by the provider to track the message.</param>
/// <param name="Status">The initial status of the message (e.g., "queued", "sent").</param>
public record SmsSendResult(string MessageId, string? Status = null);
