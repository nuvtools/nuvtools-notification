namespace NuvTools.Notification.Chat;

/// <summary>
/// A file to send, or one that was received.
/// </summary>
/// <param name="Content">The bytes of the file.</param>
/// <param name="ContentType">The MIME type, such as <c>application/pdf</c>.</param>
/// <param name="FileName">The file name, when known.</param>
public record ChatFile(byte[] Content, string ContentType, string? FileName = null);
