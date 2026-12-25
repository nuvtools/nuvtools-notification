using NuvTools.Notification.Meta.WhatsApp.Configuration;

namespace NuvTools.Notification.Meta.WhatsApp.CloudApi.Configuration;

/// <summary>
/// Contains the Meta WhatsApp configuration that should be loaded from appsettings file.
/// <para>The default section name is "MetaWhatsApp"</para>
/// </summary>
/// <remarks>
/// <see cref="WhatsAppConfigurationSection.From"/> is the phone number ID of the default sender. It, the
/// token and the account are only defaults: a product whose customers connect their own numbers gives
/// them in each call, through <see cref="WhatsAppSender"/> and <see cref="WhatsAppAccount"/>.
/// </remarks>
public class MetaWhatsAppConfigurationSection : WhatsAppConfigurationSection
{
    /// <summary>
    /// The default base address of the Graph API.
    /// </summary>
    public const string DefaultBaseUrl = "https://graph.facebook.com/";

    /// <summary>
    /// The default version of the Graph API.
    /// </summary>
    public const string DefaultApiVersion = "v26.0";

    /// <summary>
    /// Gets or sets the default access token, from a system user of the business.
    /// </summary>
    public string? AccessToken { get; set; }

    /// <summary>
    /// Gets or sets the default WhatsApp business account (messaging account) ID.
    /// </summary>
    public string? AccountId { get; set; }

    /// <summary>
    /// Gets or sets the ID of the Meta app. Required only to connect customer accounts.
    /// </summary>
    public string? AppId { get; set; }

    /// <summary>
    /// Gets or sets the secret of the Meta app, which signs the webhooks and connects customer accounts.
    /// </summary>
    public string? AppSecret { get; set; }

    /// <summary>
    /// Gets or sets the text chosen when the webhook was configured in the Meta app.
    /// </summary>
    public string? WebhookVerifyToken { get; set; }

    /// <summary>
    /// Gets or sets the version of the Graph API. Defaults to <see cref="DefaultApiVersion"/>.
    /// </summary>
    public string ApiVersion { get; set; } = DefaultApiVersion;

    /// <summary>
    /// Gets or sets the base address of the Graph API. Defaults to <see cref="DefaultBaseUrl"/>.
    /// </summary>
    public string BaseUrl { get; set; } = DefaultBaseUrl;
}
