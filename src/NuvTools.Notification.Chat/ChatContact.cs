namespace NuvTools.Notification.Chat;

/// <summary>
/// The person on the other side of a conversation.
/// </summary>
public record ChatContact
{
    /// <summary>Gets the phone number in E.164 format, when the channel informs it.</summary>
    public string? PhoneNumber { get; init; }

    /// <summary>Gets the channel's identifier of the person.</summary>
    public string? Id { get; init; }

    /// <summary>Gets the name the person chose in the channel. It proves nothing about who they are.</summary>
    public string? Name { get; init; }
}
