namespace NuvTools.Notification.Chat.WhatsApp.Meta;

/// <summary>
/// A template as the provider knows it.
/// </summary>
/// <param name="Id">The provider's identifier.</param>
/// <param name="Name">The name.</param>
/// <param name="Language">The language code.</param>
/// <param name="Status">The status as the provider names it, such as <c>APPROVED</c>, <c>PENDING</c> or <c>REJECTED</c>.</param>
/// <param name="Category">The category as the provider names it. The provider may change the one that was asked for.</param>
public record MetaWhatsAppTemplateInfo(string Id, string Name, string Language, string Status, string? Category);
