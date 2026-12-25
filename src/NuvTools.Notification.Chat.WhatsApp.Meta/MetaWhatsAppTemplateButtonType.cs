namespace NuvTools.Notification.Chat.WhatsApp.Meta;

/// <summary>
/// The kind of a template button.
/// </summary>
public enum MetaWhatsAppTemplateButtonType
{
    /// <summary>Answers the message.</summary>
    QuickReply,

    /// <summary>Opens an address.</summary>
    Url,

    /// <summary>Calls a phone number.</summary>
    PhoneNumber
}
