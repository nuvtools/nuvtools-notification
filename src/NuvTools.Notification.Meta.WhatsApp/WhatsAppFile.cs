namespace NuvTools.Notification.Meta.WhatsApp;


/// <summary>
/// A file to upload, or one that was downloaded.
/// </summary>
/// <param name="Content">The bytes of the file.</param>
/// <param name="ContentType">The MIME type, such as <c>application/pdf</c>.</param>
/// <param name="FileName">The file name, when known.</param>
public record WhatsAppFile(byte[] Content, string ContentType, string? FileName = null);
