namespace NuvTools.Notification.Chat;

/// <summary>
/// How far a sent message has got.
/// </summary>
public enum ChatMessageStatus
{
    /// <summary>A status this library does not know.</summary>
    Unknown,

    /// <summary>Sent by the provider.</summary>
    Sent,

    /// <summary>Delivered to the person's device.</summary>
    Delivered,

    /// <summary>Read by the person. It may arrive without <see cref="Delivered"/> before it.</summary>
    Read,

    /// <summary>A voice message that was played.</summary>
    Played,

    /// <summary>Not delivered. See <see cref="ChatStatusUpdate.Errors"/>.</summary>
    Failed
}
