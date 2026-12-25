namespace NuvTools.Notification.Chat;

/// <summary>
/// Who a message goes to: a phone number, or the identifier the channel gives to a person, group or conversation.
/// </summary>
public sealed record ChatRecipient
{
    private ChatRecipient() { }

    /// <summary>
    /// Gets the phone number in E.164 format, for a channel that reaches people by it.
    /// </summary>
    public string? PhoneNumber { get; private init; }

    /// <summary>
    /// Gets the channel's identifier of the person, group or conversation.
    /// </summary>
    public string? Id { get; private init; }

    /// <summary>
    /// Creates a recipient from a phone number.
    /// </summary>
    /// <param name="phoneNumber">
    /// The number with the plus sign and the country code. Spaces, hyphens, dots and parentheses are removed.
    /// </param>
    /// <exception cref="ArgumentException">
    /// The number is not international. It is refused rather than sent, because a provider may assume
    /// the country of the sender and deliver the message to somebody else.
    /// </exception>
    public static ChatRecipient FromPhoneNumber(string phoneNumber)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(phoneNumber);

        var number = string.Concat(phoneNumber.Where(c => !char.IsWhiteSpace(c) && c is not ('-' or '.' or '(' or ')')));

        if (number.Length is < 8 or > 16 || number[0] != '+' || !number.Skip(1).All(char.IsAsciiDigit))
            throw new ArgumentException("The phone number must be in E.164 format, starting with '+' and the country code.", nameof(phoneNumber));

        return new ChatRecipient { PhoneNumber = number };
    }

    /// <summary>
    /// Creates a recipient from the channel's identifier of a person, group or conversation.
    /// </summary>
    /// <param name="id">The identifier.</param>
    public static ChatRecipient FromId(string id)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(id);
        return new ChatRecipient { Id = id };
    }
}
