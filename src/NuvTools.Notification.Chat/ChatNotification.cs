namespace NuvTools.Notification.Chat;

/// <summary>
/// What one request of the provider carries. It may mix several senders and accounts.
/// </summary>
/// <remarks>
/// Providers repeat a request that was not answered with 200, and do not promise the order. Handle the same
/// message or status twice without effect.
/// </remarks>
public record ChatNotification
{
    /// <summary>Gets the messages people sent.</summary>
    public IReadOnlyList<ChatReceivedMessage> Messages { get; init; } = [];

    /// <summary>Gets the updates of messages the business sent. Not every channel informs them.</summary>
    public IReadOnlyList<ChatStatusUpdate> Statuses { get; init; } = [];
}
