namespace NuvTools.Notification.Meta.WhatsApp;


/// <summary>
/// Validates and reads the notifications the provider posts to the application.
/// </summary>
public interface IWhatsAppWebhookService
{
    /// <summary>
    /// Answers the request the provider makes once to confirm the webhook address.
    /// </summary>
    /// <param name="mode">The requested mode (<c>hub.mode</c>).</param>
    /// <param name="verifyToken">The token sent by the provider (<c>hub.verify_token</c>).</param>
    /// <param name="challenge">The challenge sent by the provider (<c>hub.challenge</c>).</param>
    /// <returns>The text to answer with status 200, or <c>null</c> when the request must be refused.</returns>
    string? ConfirmSubscription(string? mode, string? verifyToken, string? challenge);

    /// <summary>
    /// Checks that a notification was signed by the provider.
    /// </summary>
    /// <param name="signature">The signature header (<c>X-Hub-Signature-256</c>).</param>
    /// <param name="body">The request body, byte by byte as received. A body serialized again does not match.</param>
    bool IsValidRequest(string? signature, ReadOnlySpan<byte> body);

    /// <summary>
    /// Reads a notification. Call <see cref="IsValidRequest"/> first.
    /// </summary>
    /// <param name="body">The request body.</param>
    /// <returns>What the notification carries. Kinds this library does not know are left out.</returns>
    WhatsAppNotification Read(ReadOnlyMemory<byte> body);
}
