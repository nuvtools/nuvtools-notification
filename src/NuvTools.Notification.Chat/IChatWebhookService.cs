namespace NuvTools.Notification.Chat;

/// <summary>
/// Receives what a chat channel posts to the application: messages people sent and the status of the ones
/// the business sent.
/// </summary>
public interface IChatWebhookService
{
    /// <summary>
    /// Gets the name of the channel, the same as <see cref="IChatService.Channel"/>.
    /// </summary>
    string Channel { get; }

    /// <summary>
    /// Checks that a request came from the provider and reads it. The requests a provider makes only to
    /// confirm the address are recognized and answered too, so one endpoint can serve every channel.
    /// </summary>
    /// <param name="request">The request as it arrived.</param>
    /// <param name="cancellationToken">The token to monitor for cancellation requests.</param>
    /// <returns>Whether the request is genuine, what to answer and what it carries.</returns>
    /// <exception cref="ChatException">The request is genuine but cannot be read, or a setting is missing.</exception>
    Task<ChatWebhookResult> ReceiveAsync(ChatWebhookRequest request, CancellationToken cancellationToken = default);
}
