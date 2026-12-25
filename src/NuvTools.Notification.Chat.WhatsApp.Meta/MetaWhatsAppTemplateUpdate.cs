namespace NuvTools.Notification.Chat.WhatsApp.Meta;

/// <summary>
/// A change in the status of a template, such as its approval.
/// </summary>
/// <param name="TemplateId">The provider's identifier of the template.</param>
/// <param name="AccountId">The account that owns it (<see cref="MetaWhatsAppAccount.Id"/>).</param>
/// <param name="Name">The name.</param>
/// <param name="Language">The language code.</param>
/// <param name="Status">The status as the provider names it, such as <c>APPROVED</c>, <c>REJECTED</c> or <c>PAUSED</c>.</param>
/// <param name="Reason">Why it was rejected, when the provider informs it.</param>
public record MetaWhatsAppTemplateUpdate(string TemplateId, string AccountId, string Name, string Language, string Status, string? Reason);
