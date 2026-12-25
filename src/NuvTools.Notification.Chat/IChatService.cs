namespace NuvTools.Notification.Chat;

/// <summary>
/// Sends messages to people through a chat channel (WhatsApp, Telegram, Slack...), regardless of the
/// underlying infrastructure.
/// </summary>
/// <remarks>
/// This is the only contract the application layer needs to send. An application that uses several channels
/// registers one implementation for each, receives <c>IEnumerable&lt;IChatService&gt;</c> and picks by
/// <see cref="Channel"/>.
/// </remarks>
public interface IChatService
{
    /// <summary>
    /// Gets the name of the channel, such as <c>WhatsApp</c>. Two providers of one channel share the name.
    /// </summary>
    string Channel { get; }

    /// <summary>
    /// Sends a message.
    /// </summary>
    /// <param name="message">The message, with its recipient and content.</param>
    /// <param name="cancellationToken">The token to monitor for cancellation requests.</param>
    /// <returns>The provider's reference of the accepted message. Acceptance is not delivery.</returns>
    /// <exception cref="NotSupportedException">The message uses something the channel does not have.</exception>
    /// <exception cref="ChatException">The provider refused the message.</exception>
    Task<ChatSendResult> SendAsync(ChatMessage message, CancellationToken cancellationToken = default);

    /// <summary>
    /// Marks a received message as read, which shows the person the read receipt.
    /// </summary>
    /// <param name="message">The received message.</param>
    /// <param name="sender">
    /// The sender that received it, with its credential. If <c>null</c>, the one named by the message is used
    /// with the configured credential.
    /// </param>
    /// <param name="cancellationToken">The token to monitor for cancellation requests.</param>
    /// <exception cref="NotSupportedException">The channel has no read receipt.</exception>
    /// <exception cref="ChatException">The provider refused the request.</exception>
    Task MarkAsReadAsync(ChatReceivedMessage message, ChatSender? sender = null, CancellationToken cancellationToken = default);

    /// <summary>
    /// Downloads a file received in a message.
    /// </summary>
    /// <param name="fileId">The identifier of the file (<see cref="ChatReceivedFile.Id"/>).</param>
    /// <param name="sender">The sender that received it, or <c>null</c> for the configured one.</param>
    /// <param name="cancellationToken">The token to monitor for cancellation requests.</param>
    /// <returns>The file.</returns>
    /// <exception cref="ChatException">The provider refused the request.</exception>
    Task<ChatFile> DownloadFileAsync(string fileId, ChatSender? sender = null, CancellationToken cancellationToken = default);
}
