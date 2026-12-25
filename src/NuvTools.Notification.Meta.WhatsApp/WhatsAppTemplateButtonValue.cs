namespace NuvTools.Notification.Meta.WhatsApp;


/// <summary>
/// What is sent for a button of a template.
/// </summary>
/// <param name="Index">The position of the button in the template, from 0.</param>
/// <param name="Type">
/// The kind of button: <see cref="WhatsAppTemplateButtonType.QuickReply"/> or <see cref="WhatsAppTemplateButtonType.Url"/>.
/// </param>
/// <param name="Value">
/// For a quick reply, the value received in <see cref="WhatsAppReceivedMessage.ButtonId"/>; for an
/// address, the text that replaces its variable.
/// </param>
public record WhatsAppTemplateButtonValue(int Index, WhatsAppTemplateButtonType Type, string Value);
