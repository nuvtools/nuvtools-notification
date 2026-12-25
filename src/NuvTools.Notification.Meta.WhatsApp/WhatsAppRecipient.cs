namespace NuvTools.Notification.Meta.WhatsApp;


/// <summary>
/// Who a message goes to: a phone number or, for a person whose number is hidden, the provider's user identifier.
/// </summary>
public sealed record WhatsAppRecipient
{
    private WhatsAppRecipient() { }

    /// <summary>
    /// Gets the phone number in E.164 format.
    /// </summary>
    public string? PhoneNumber { get; private init; }

    /// <summary>
    /// Gets the provider's identifier of the person, valid only for the business that received it.
    /// </summary>
    public string? UserId { get; private init; }

    /// <summary>
    /// Creates a recipient from a phone number.
    /// </summary>
    /// <param name="phoneNumber">
    /// The number with the plus sign and the country code. Spaces, hyphens, dots and parentheses are removed.
    /// </param>
    /// <exception cref="ArgumentException">
    /// The number is not international. It is refused rather than sent, because the provider would assume
    /// the country of the sender and could deliver the message to somebody else.
    /// </exception>
    public static WhatsAppRecipient FromPhoneNumber(string phoneNumber)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(phoneNumber);

        var number = string.Concat(phoneNumber.Where(c => !char.IsWhiteSpace(c) && c is not ('-' or '.' or '(' or ')')));

        if (number.Length is < 8 or > 16 || number[0] != '+' || !number.Skip(1).All(char.IsAsciiDigit))
            throw new ArgumentException("The phone number must be in E.164 format, starting with '+' and the country code.", nameof(phoneNumber));

        return new WhatsAppRecipient { PhoneNumber = number };
    }

    /// <summary>
    /// Creates a recipient from the identifier received in <see cref="WhatsAppContact.UserId"/>.
    /// </summary>
    /// <param name="userId">The provider's identifier of the person.</param>
    public static WhatsAppRecipient FromUserId(string userId)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(userId);
        return new WhatsAppRecipient { UserId = userId };
    }
}
