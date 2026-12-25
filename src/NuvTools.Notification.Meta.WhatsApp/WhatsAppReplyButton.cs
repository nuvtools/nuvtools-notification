namespace NuvTools.Notification.Meta.WhatsApp;


/// <summary>
/// A button the person taps to answer.
/// </summary>
/// <param name="Id">The value received in <see cref="WhatsAppReceivedMessage.ButtonId"/> when it is tapped.</param>
/// <param name="Title">The label.</param>
public record WhatsAppReplyButton(string Id, string Title);
