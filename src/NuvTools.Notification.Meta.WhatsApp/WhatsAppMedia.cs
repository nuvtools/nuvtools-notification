namespace NuvTools.Notification.Meta.WhatsApp;


/// <summary>
/// A picture, document, audio or video.
/// </summary>
public sealed record WhatsAppMedia : WhatsAppContent
{
    private WhatsAppMedia() { }

    /// <summary>Gets the kind of media.</summary>
    public WhatsAppMediaType Type { get; private init; }

    /// <summary>Gets the identifier of an uploaded file.</summary>
    public string? Id { get; private init; }

    /// <summary>Gets the public address of the file.</summary>
    public string? Link { get; private init; }

    /// <summary>Gets the text shown with the media. Audio has none.</summary>
    public string? Caption { get; init; }

    /// <summary>Gets the file name shown to the person. Only a document has one.</summary>
    public string? FileName { get; init; }

    /// <summary>
    /// Uses a file uploaded with <see cref="IWhatsAppService.UploadMediaAsync"/>. Prefer it for anything
    /// private: the file is never on a public address.
    /// </summary>
    /// <param name="type">The kind of media.</param>
    /// <param name="id">The identifier returned by the upload.</param>
    public static WhatsAppMedia FromId(WhatsAppMediaType type, string id)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(id);
        return new WhatsAppMedia { Type = type, Id = id };
    }

    /// <summary>
    /// Uses a file the provider downloads from a public address.
    /// </summary>
    /// <param name="type">The kind of media.</param>
    /// <param name="link">The address of the file.</param>
    public static WhatsAppMedia FromLink(WhatsAppMediaType type, Uri link)
    {
        ArgumentNullException.ThrowIfNull(link);
        return new WhatsAppMedia { Type = type, Link = link.AbsoluteUri };
    }
}
