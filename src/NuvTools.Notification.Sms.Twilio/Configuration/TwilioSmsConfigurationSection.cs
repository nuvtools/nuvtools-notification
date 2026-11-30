using NuvTools.Notification.Sms.Configuration;

namespace NuvTools.Notification.Sms.Twilio.Configuration;

/// <summary>
/// Contains the Twilio SMS configuration that should be loaded from appsettings file.
/// <para>The default section name is "SmsTwilio"</para>
/// </summary>
/// <remarks>
/// Extends <see cref="SmsConfigurationSection"/> with the Twilio SMS API settings, inheriting the shared
/// sender defaults.
/// </remarks>
public class TwilioSmsConfigurationSection : SmsConfigurationSection
{
    /// <summary>
    /// Gets or sets the Twilio Account SID (e.g., "ACxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxx").
    /// </summary>
    public required string AccountSid { get; set; }

    /// <summary>
    /// Gets or sets the Twilio Auth Token used for authentication.
    /// </summary>
    public required string AuthToken { get; set; }

    /// <summary>
    /// Gets or sets the webhook URL used for validating incoming Twilio requests.
    /// This is the exact URL configured in the Twilio console that Twilio signs its requests with.
    /// </summary>
    /// <remarks>
    /// Required for webhook signature validation. The URL cannot be rebuilt from the request because
    /// reverse proxies and gateways may rewrite the host and path before the request reaches the app.
    /// </remarks>
    public string? WebhookUrl { get; set; }
}
