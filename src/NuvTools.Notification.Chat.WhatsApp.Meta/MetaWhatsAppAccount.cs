using System.Text;

namespace NuvTools.Notification.Chat.WhatsApp.Meta;

/// <summary>
/// A WhatsApp business account: what owns the templates and the notifications of one or more numbers.
/// </summary>
/// <param name="Id">The provider's identifier of the account.</param>
public record MetaWhatsAppAccount(string Id)
{
    /// <summary>
    /// Gets the access token of the business that owns the account.
    /// If not set, the configured token is used.
    /// </summary>
    public string? AccessToken { get; init; }

    /// <summary>
    /// Writes the record without the access token, so logging it never exposes the credential.
    /// </summary>
    /// <param name="builder">The builder to write to.</param>
    protected virtual bool PrintMembers(StringBuilder builder)
    {
        builder.Append($"Id = {Id}");
        return true;
    }
}
