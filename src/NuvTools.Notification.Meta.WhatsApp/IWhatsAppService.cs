namespace NuvTools.Notification.Meta.WhatsApp;


/// <summary>
/// Sends WhatsApp messages and handles their media, regardless of the underlying infrastructure.
/// </summary>
public interface IWhatsAppService
{
    /// <summary>
    /// Sends a message.
    /// </summary>
    /// <param name="message">The message, with its recipient and content.</param>
    /// <param name="cancellationToken">The token to monitor for cancellation requests.</param>
    /// <returns>The provider's reference of the accepted message. Acceptance is not delivery.</returns>
    Task<WhatsAppSendResult> SendAsync(WhatsAppMessage message, CancellationToken cancellationToken = default);

    /// <summary>
    /// Marks a received message as read, which shows the person the read receipt.
    /// </summary>
    /// <param name="messageId">The identifier of the received message.</param>
    /// <param name="sender">The number that received it, or <c>null</c> for the configured one.</param>
    /// <param name="cancellationToken">The token to monitor for cancellation requests.</param>
    Task MarkAsReadAsync(string messageId, WhatsAppSender? sender = null, CancellationToken cancellationToken = default);

    /// <summary>
    /// Uploads a file, to be sent later through <see cref="WhatsAppMedia.FromId"/>.
    /// </summary>
    /// <param name="file">The file to upload.</param>
    /// <param name="sender">The number that will send it, or <c>null</c> for the configured one.</param>
    /// <param name="cancellationToken">The token to monitor for cancellation requests.</param>
    /// <returns>The identifier of the uploaded media.</returns>
    Task<string> UploadMediaAsync(WhatsAppFile file, WhatsAppSender? sender = null, CancellationToken cancellationToken = default);

    /// <summary>
    /// Downloads a file received in a message.
    /// </summary>
    /// <param name="mediaId">The identifier of the media (<see cref="WhatsAppReceivedMedia.Id"/>).</param>
    /// <param name="sender">The number that received it, or <c>null</c> for the configured one.</param>
    /// <param name="cancellationToken">The token to monitor for cancellation requests.</param>
    /// <returns>The file.</returns>
    Task<WhatsAppFile> DownloadMediaAsync(string mediaId, WhatsAppSender? sender = null, CancellationToken cancellationToken = default);
}
