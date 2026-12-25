namespace NuvTools.Notification.Chat;

/// <summary>
/// Represents the result of a chat send operation.
/// </summary>
/// <param name="MessageId">The provider's identifier of the message, repeated in each of its status updates.</param>
/// <param name="Status">The initial status, when the provider informs one.</param>
public record ChatSendResult(string MessageId, string? Status = null)
{
    /// <summary>
    /// Gets the identifier of the file that was uploaded, to send it again with <see cref="ChatMedia.FromId"/>.
    /// Providers discard it after some time.
    /// </summary>
    public string? MediaId { get; init; }
}
