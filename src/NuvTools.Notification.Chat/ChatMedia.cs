namespace NuvTools.Notification.Chat;

/// <summary>
/// A picture, document, audio or video.
/// </summary>
public sealed record ChatMedia : ChatContent
{
    private ChatMedia() { }

    /// <summary>Gets the kind of media.</summary>
    public ChatMediaType Type { get; private init; }

    /// <summary>Gets the file to send.</summary>
    public ChatFile? File { get; private init; }

    /// <summary>Gets the provider's identifier of a file it already has.</summary>
    public string? Id { get; private init; }

    /// <summary>Gets the public address of the file.</summary>
    public string? Link { get; private init; }

    /// <summary>Gets the text shown with the media.</summary>
    public string? Caption { get; init; }

    /// <summary>Gets the file name shown to the person. If not set, the name of <see cref="File"/> is used.</summary>
    public string? FileName { get; init; }

    /// <summary>
    /// Sends a file. Prefer it for anything private: the file is never on a public address.
    /// </summary>
    /// <param name="type">The kind of media.</param>
    /// <param name="file">The file.</param>
    public static ChatMedia FromFile(ChatMediaType type, ChatFile file)
    {
        ArgumentNullException.ThrowIfNull(file);
        return new ChatMedia { Type = type, File = file };
    }

    /// <summary>
    /// Sends again a file the provider already has, without uploading it.
    /// </summary>
    /// <param name="type">The kind of media.</param>
    /// <param name="id">The identifier returned in <see cref="ChatSendResult.MediaId"/>.</param>
    public static ChatMedia FromId(ChatMediaType type, string id)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(id);
        return new ChatMedia { Type = type, Id = id };
    }

    /// <summary>
    /// Sends a file the provider downloads from a public address.
    /// </summary>
    /// <param name="type">The kind of media.</param>
    /// <param name="link">The address of the file.</param>
    public static ChatMedia FromLink(ChatMediaType type, Uri link)
    {
        ArgumentNullException.ThrowIfNull(link);
        return new ChatMedia { Type = type, Link = link.AbsoluteUri };
    }
}
