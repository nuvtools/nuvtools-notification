namespace NuvTools.Notification.Chat.WhatsApp.Meta;

/// <summary>
/// Connects the WhatsApp account of a customer, so a product can send from the customer's own number.
/// </summary>
public interface IMetaWhatsAppAccountService
{
    /// <summary>
    /// Exchanges the code returned by the provider's sign-up window for the customer's access token.
    /// </summary>
    /// <param name="code">The short-lived code received by the browser.</param>
    /// <param name="cancellationToken">The token to monitor for cancellation requests.</param>
    /// <returns>The customer's access token. It is a credential: store it encrypted.</returns>
    Task<string> ExchangeCodeAsync(string code, CancellationToken cancellationToken = default);

    /// <summary>
    /// Starts receiving the notifications (messages and statuses) of an account.
    /// </summary>
    /// <param name="account">The account, or <c>null</c> for the configured one.</param>
    /// <param name="cancellationToken">The token to monitor for cancellation requests.</param>
    Task SubscribeAsync(MetaWhatsAppAccount? account = null, CancellationToken cancellationToken = default);

    /// <summary>
    /// Stops receiving the notifications of an account.
    /// </summary>
    /// <param name="account">The account, or <c>null</c> for the configured one.</param>
    /// <param name="cancellationToken">The token to monitor for cancellation requests.</param>
    Task UnsubscribeAsync(MetaWhatsAppAccount? account = null, CancellationToken cancellationToken = default);

    /// <summary>
    /// Registers a phone number for use through the API.
    /// </summary>
    /// <param name="pin">The 6-digit two-step verification PIN to set on the number.</param>
    /// <param name="sender">The number to register, or <c>null</c> for the configured one.</param>
    /// <param name="cancellationToken">The token to monitor for cancellation requests.</param>
    /// <remarks>Skip this for a number the customer keeps using in the WhatsApp Business app: it is registered already.</remarks>
    Task RegisterPhoneNumberAsync(string pin, ChatSender? sender = null, CancellationToken cancellationToken = default);
}
