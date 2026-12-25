namespace NuvTools.Notification.Chat.WhatsApp.Meta;

/// <summary>
/// What one request of Meta carries, with what exists only in the WhatsApp Business Platform.
/// </summary>
public record MetaWhatsAppNotification : ChatNotification
{
    /// <summary>Gets the updates of templates, such as an approval.</summary>
    public IReadOnlyList<MetaWhatsAppTemplateUpdate> Templates { get; init; } = [];
}
