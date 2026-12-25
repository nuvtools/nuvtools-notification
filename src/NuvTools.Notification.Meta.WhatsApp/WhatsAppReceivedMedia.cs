namespace NuvTools.Notification.Meta.WhatsApp;


/// <summary>
/// A file attached to a received message.
/// </summary>
/// <param name="Id">The identifier to download it with. It expires.</param>
/// <param name="ContentType">The MIME type.</param>
/// <param name="FileName">The file name, for a document.</param>
public record WhatsAppReceivedMedia(string Id, string? ContentType, string? FileName);
