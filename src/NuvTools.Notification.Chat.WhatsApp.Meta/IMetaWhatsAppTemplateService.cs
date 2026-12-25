namespace NuvTools.Notification.Chat.WhatsApp.Meta;

/// <summary>
/// Manages the message templates of a WhatsApp business account.
/// </summary>
/// <remarks>
/// A business can only start a conversation with a template the provider has approved. Templates belong
/// to one account: each connected customer needs its own.
/// </remarks>
public interface IMetaWhatsAppTemplateService
{
    /// <summary>
    /// Submits a template for approval.
    /// </summary>
    /// <param name="template">The template to create.</param>
    /// <param name="account">The account that will own it, or <c>null</c> for the configured one.</param>
    /// <param name="cancellationToken">The token to monitor for cancellation requests.</param>
    /// <returns>The created template, whose status is usually still pending.</returns>
    Task<MetaWhatsAppTemplateInfo> CreateAsync(MetaWhatsAppTemplateDefinition template, MetaWhatsAppAccount? account = null, CancellationToken cancellationToken = default);

    /// <summary>
    /// Lists every template of the account.
    /// </summary>
    /// <param name="account">The account, or <c>null</c> for the configured one.</param>
    /// <param name="cancellationToken">The token to monitor for cancellation requests.</param>
    Task<IReadOnlyList<MetaWhatsAppTemplateInfo>> ListAsync(MetaWhatsAppAccount? account = null, CancellationToken cancellationToken = default);

    /// <summary>
    /// Deletes a template.
    /// </summary>
    /// <param name="name">The name of the template.</param>
    /// <param name="templateId">The identifier of one language version. Without it, <b>every language</b> of the name is deleted.</param>
    /// <param name="account">The account, or <c>null</c> for the configured one.</param>
    /// <param name="cancellationToken">The token to monitor for cancellation requests.</param>
    Task DeleteAsync(string name, string? templateId = null, MetaWhatsAppAccount? account = null, CancellationToken cancellationToken = default);
}
