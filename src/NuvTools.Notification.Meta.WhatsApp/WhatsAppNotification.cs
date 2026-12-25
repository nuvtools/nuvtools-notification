namespace NuvTools.Notification.Meta.WhatsApp;


/// <summary>
/// What one request of the provider carries. It may mix several numbers and accounts.
/// </summary>
/// <remarks>
/// The provider repeats a request that was not answered with 200, and does not promise the order. Handle
/// the same message or status twice without effect.
/// </remarks>
public record WhatsAppNotification
{
    /// <summary>Gets the messages people sent.</summary>
    public IReadOnlyList<WhatsAppReceivedMessage> Messages { get; init; } = [];

    /// <summary>Gets the updates of messages the business sent.</summary>
    public IReadOnlyList<WhatsAppStatusUpdate> Statuses { get; init; } = [];

    /// <summary>Gets the updates of templates.</summary>
    public IReadOnlyList<WhatsAppTemplateUpdate> Templates { get; init; } = [];
}
