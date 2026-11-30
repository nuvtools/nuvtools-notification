namespace NuvTools.Notification.Sms.Configuration;

/// <summary>
/// Contains the SMS settings shared by every provider, loaded from the appsettings file.
/// <para>The default section name is "Sms"</para>
/// </summary>
/// <remarks>
/// Provider specific packages derive from this class to add their own settings, keeping infrastructure
/// details out of the abstraction. Bind the derived section with
/// <see cref="ServiceCollectionExtensions.AddSmsConfiguration{T}"/>.
/// </remarks>
public class SmsConfigurationSection
{
    /// <summary>
    /// Gets or sets the default sender phone number in E.164 format to use when not explicitly specified in the message.
    /// </summary>
    public string? From { get; set; }
}
