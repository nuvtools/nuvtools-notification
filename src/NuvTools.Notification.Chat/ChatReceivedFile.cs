namespace NuvTools.Notification.Chat;

/// <summary>
/// A file attached to a received message.
/// </summary>
/// <param name="Id">The identifier to download it with (<see cref="IChatService.DownloadFileAsync"/>). It may expire.</param>
/// <param name="ContentType">The MIME type.</param>
/// <param name="FileName">The file name, when the channel informs one.</param>
public record ChatReceivedFile(string Id, string? ContentType, string? FileName);
