namespace NuvTools.Notification.Chat;

/// <summary>
/// A message a person sent to the business.
/// </summary>
/// <param name="Id">The provider's identifier of the message.</param>
/// <param name="SenderId">The business sender that received it (<see cref="ChatSender.Id"/>).</param>
/// <param name="From">Who sent it.</param>
/// <param name="Type">The kind of message as the provider names it, such as <c>text</c> or <c>image</c>.</param>
/// <param name="Timestamp">When it was sent.</param>
public record ChatReceivedMessage(string Id, string SenderId, ChatContact From, string Type, DateTimeOffset Timestamp)
{
    /// <summary>Gets the provider's account that received it (<see cref="ChatSender.AccountId"/>).</summary>
    public string? AccountId { get; init; }

    /// <summary>Gets the group, channel or conversation it was sent in, when it is not simply the person.</summary>
    public string? ConversationId { get; init; }

    /// <summary>Gets the text, the label of the tapped option, or the caption of the file.</summary>
    public string? Text { get; init; }

    /// <summary>Gets the value of the tapped button or list option.</summary>
    public string? ButtonId { get; init; }

    /// <summary>Gets the identifier of the message this one answers.</summary>
    public string? ReplyToMessageId { get; init; }

    /// <summary>Gets the attached files.</summary>
    public IReadOnlyList<ChatReceivedFile> Files { get; init; } = [];

    /// <summary>Gets why the message could not be delivered to the business, for a kind the provider does not support.</summary>
    public IReadOnlyList<ChatError> Errors { get; init; } = [];

    /// <summary>
    /// Creates the recipient of an answer: the conversation the message was sent in or, without one, the person.
    /// </summary>
    /// <exception cref="InvalidOperationException">The message identifies neither.</exception>
    public ChatRecipient ToRecipient() =>
        ConversationId is not null ? ChatRecipient.FromId(ConversationId)
        : From.PhoneNumber is not null ? ChatRecipient.FromPhoneNumber(From.PhoneNumber)
        : From.Id is not null ? ChatRecipient.FromId(From.Id)
        : throw new InvalidOperationException("The message has neither a conversation nor a person to answer to.");
}
