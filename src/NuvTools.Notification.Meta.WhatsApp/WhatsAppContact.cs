namespace NuvTools.Notification.Meta.WhatsApp;


/// <summary>
/// The person on the other side of a conversation.
/// </summary>
public record WhatsAppContact
{
    /// <summary>Gets the phone number in E.164 format, or <c>null</c> when the person hides it behind a user name.</summary>
    public string? PhoneNumber { get; init; }

    /// <summary>Gets the provider's identifier of the person, valid only for this business.</summary>
    public string? UserId { get; init; }

    /// <summary>Gets the name the person chose in WhatsApp. It proves nothing about who they are.</summary>
    public string? Name { get; init; }

    /// <summary>
    /// Creates the recipient of an answer to this person.
    /// </summary>
    /// <exception cref="InvalidOperationException">The contact has neither a phone number nor an identifier.</exception>
    public WhatsAppRecipient ToRecipient() =>
        PhoneNumber is not null ? WhatsAppRecipient.FromPhoneNumber(PhoneNumber)
        : UserId is not null ? WhatsAppRecipient.FromUserId(UserId)
        : throw new InvalidOperationException("The contact has neither a phone number nor a user identifier.");
}
