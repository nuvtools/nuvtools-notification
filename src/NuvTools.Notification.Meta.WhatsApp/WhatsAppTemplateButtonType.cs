namespace NuvTools.Notification.Meta.WhatsApp;


/// <summary>
/// The kind of a template button.
/// </summary>
public enum WhatsAppTemplateButtonType
{
    /// <summary>Answers the message.</summary>
    QuickReply,

    /// <summary>Opens an address.</summary>
    Url,

    /// <summary>Calls a phone number.</summary>
    PhoneNumber
}
