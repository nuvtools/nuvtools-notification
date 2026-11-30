namespace NuvTools.Notification.Sms.Twilio;

/// <summary>
/// Extends <see cref="ISmsService"/> with Twilio-specific features.
/// </summary>
/// <remarks>
/// Use this interface when you need Twilio-specific functionality like webhook signature validation.
/// For general SMS sending, depend on <see cref="ISmsService"/> instead.
/// </remarks>
public interface ITwilioSmsService : ISmsService
{
    /// <summary>
    /// Validates an incoming Twilio webhook request signature.
    /// </summary>
    /// <param name="signature">The X-Twilio-Signature header value from the incoming request.</param>
    /// <param name="formData">The form data from the webhook request body.</param>
    /// <returns><c>true</c> if the signature is valid; otherwise, <c>false</c>.</returns>
    /// <remarks>
    /// The validation uses the configured <see cref="Configuration.TwilioSmsConfigurationSection.WebhookUrl"/>
    /// and <see cref="Configuration.TwilioSmsConfigurationSection.AuthToken"/> to verify the signature.
    /// The webhook URL must match exactly what is configured in the Twilio console.
    /// </remarks>
    bool IsValidWebhookRequest(string? signature, IReadOnlyDictionary<string, string> formData);
}
