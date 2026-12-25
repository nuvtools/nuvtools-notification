namespace NuvTools.Notification.Meta.WhatsApp.Configuration;

/// <summary>
/// Contains the WhatsApp settings shared by every provider, loaded from the appsettings file.
/// <para>The default section name is "WhatsApp"</para>
/// </summary>
/// <remarks>
/// Provider specific packages derive from this class to add their own settings, keeping infrastructure
/// details out of the abstraction. Bind the derived section with
/// <see cref="ServiceCollectionExtensions.AddWhatsAppConfiguration{T}"/>.
/// </remarks>
public class WhatsAppConfigurationSection
{
    /// <summary>
    /// Gets or sets the provider's identifier of the sender used when the message does not name one.
    /// </summary>
    public string? From { get; set; }
}
