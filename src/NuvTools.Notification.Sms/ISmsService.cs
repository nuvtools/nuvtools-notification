namespace NuvTools.Notification.Sms;

/// <summary>
/// Provides SMS sending, regardless of the underlying infrastructure.
/// </summary>
/// <remarks>
/// This is the only contract the application layer needs to depend on. Provider specific packages
/// contain nothing but the implementation and its configuration.
/// </remarks>
public interface ISmsService
{
    /// <summary>
    /// Send SMS based on selected infrastructure.
    /// </summary>
    /// <param name="smsMessage">Message abstraction containing the content and its recipient.</param>
    /// <param name="cancellationToken">The token to monitor for cancellation requests.</param>
    /// <returns>The provider reference of the accepted send request.</returns>
    Task<SmsSendResult> SendAsync(SmsMessage smsMessage, CancellationToken cancellationToken = default);
}
