namespace NuvTools.Notification.Meta.WhatsApp;


/// <summary>
/// A message a person sent to the business.
/// </summary>
/// <param name="Id">The provider's identifier of the message.</param>
/// <param name="SenderId">The business number that received it (<see cref="WhatsAppSender.Id"/>).</param>
/// <param name="AccountId">The account that owns the number (<see cref="WhatsAppAccount.Id"/>).</param>
/// <param name="From">Who sent it.</param>
/// <param name="Type">The kind of message as the provider names it, such as <c>text</c>, <c>button</c> or <c>image</c>.</param>
/// <param name="Timestamp">When it was sent.</param>
public record WhatsAppReceivedMessage(string Id, string SenderId, string AccountId, WhatsAppContact From, string Type, DateTimeOffset Timestamp)
{
    /// <summary>Gets the text, the label of the tapped option, or the caption of the media.</summary>
    public string? Text { get; init; }

    /// <summary>Gets the value of the tapped button or list option.</summary>
    public string? ButtonId { get; init; }

    /// <summary>Gets the identifier of the message this one answers. A tapped button always has it.</summary>
    public string? ReplyToMessageId { get; init; }

    /// <summary>Gets the attached file.</summary>
    public WhatsAppReceivedMedia? Media { get; init; }

    /// <summary>Gets why the message could not be delivered to the business, for a kind the provider does not support.</summary>
    public IReadOnlyList<WhatsAppError> Errors { get; init; } = [];
}
