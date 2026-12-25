using System.Text;

namespace NuvTools.Notification.Chat;

/// <summary>
/// The business side of a conversation: a phone number, a bot or an app, depending on the channel.
/// </summary>
/// <param name="Id">The provider's identifier of the sender.</param>
public record ChatSender(string Id)
{
    /// <summary>
    /// Gets the credential of the sender. If not set, the configured one is used.
    /// </summary>
    public string? AccessToken { get; init; }

    /// <summary>
    /// Gets the provider's account the sender belongs to, for a provider that needs it to tell them apart.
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
