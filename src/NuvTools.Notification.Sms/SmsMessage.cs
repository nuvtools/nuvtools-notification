namespace NuvTools.Notification.Sms;

/// <summary>
/// Represents an SMS message to be sent through a provider.
/// </summary>
/// <param name="To">The recipient phone number in E.164 format (e.g., +14155551234).</param>
/// <param name="Body">The text content of the SMS message.</param>
public record SmsMessage(string To, string Body)
{
    /// <summary>
    /// Gets or sets the sender phone number in E.164 format.
    /// If not set, the provider's default sender number will be used.
    /// </summary>
    public string? From { get; init; }
}
