using System.Text;

namespace NuvTools.Notification.Meta.WhatsApp;

/// <summary>
/// The business number a message is sent from.
/// </summary>
/// <param name="Id">The provider's identifier of the number. For Meta it is the phone number ID, not the number itself.</param>
public record WhatsAppSender(string Id)
{
    /// <summary>
    /// Gets the access token of the business that owns the number.
    /// If not set, the configured token is used.
    /// </summary>
    public string? AccessToken { get; init; }

    /// <summary>
    /// Gets the account the message is billed to. Set it only when the access token reaches more than
    /// one account on the same number.
    /// </summary>
    public string? AccountId { get; init; }

    /// <summary>
    /// Writes the record without the access token, so logging it never exposes the credential.
    /// </summary>
    /// <param name="builder">The builder to write to.</param>
    protected virtual bool PrintMembers(StringBuilder builder)
    {
        builder.Append($"Id = {Id}, AccountId = {AccountId}");
        return true;
    }
}
