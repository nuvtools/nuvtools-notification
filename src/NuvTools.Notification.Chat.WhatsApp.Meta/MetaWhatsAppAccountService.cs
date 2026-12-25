using System.Text.Json.Nodes;

namespace NuvTools.Notification.Chat.WhatsApp.Meta;

/// <summary>
/// Connects customer accounts that went through Meta's Embedded Signup.
/// </summary>
internal sealed class MetaWhatsAppAccountService(MetaGraphClient client) : IMetaWhatsAppAccountService
{
    /// <inheritdoc/>
    public async Task<string> ExchangeCodeAsync(string code, CancellationToken cancellationToken = default)
    {
        var appId = MetaGraphClient.Required(client.Configuration.AppId, nameof(client.Configuration.AppId));
        var appSecret = MetaGraphClient.Required(client.Configuration.AppSecret, nameof(client.Configuration.AppSecret));

        var response = await client.SendAsync(HttpMethod.Get,
            $"oauth/access_token?client_id={Uri.EscapeDataString(appId)}&client_secret={Uri.EscapeDataString(appSecret)}&code={MetaGraphClient.Segment(code)}",
            null, null, cancellationToken).ConfigureAwait(false);

        return response.Text("access_token") ?? throw new MetaWhatsAppException("The Meta WhatsApp API returned no access token.");
    }

    /// <inheritdoc/>
    public Task SubscribeAsync(MetaWhatsAppAccount? account = null, CancellationToken cancellationToken = default) =>
        SubscriptionAsync(HttpMethod.Post, account, cancellationToken);

    /// <inheritdoc/>
    public Task UnsubscribeAsync(MetaWhatsAppAccount? account = null, CancellationToken cancellationToken = default) =>
        SubscriptionAsync(HttpMethod.Delete, account, cancellationToken);

    /// <inheritdoc/>
    public async Task RegisterPhoneNumberAsync(string pin, ChatSender? sender = null, CancellationToken cancellationToken = default)
    {
        if (pin is not { Length: 6 } || !pin.All(char.IsAsciiDigit))
            throw new ArgumentException("The PIN must have 6 digits.", nameof(pin));

        sender = client.Sender(sender);

        await client.PostAsync($"{MetaGraphClient.Segment(sender.Id)}/register", client.Token(sender.AccessToken),
            new JsonObject { ["messaging_product"] = "whatsapp", ["pin"] = pin }, cancellationToken).ConfigureAwait(false);
    }

    private async Task SubscriptionAsync(HttpMethod method, MetaWhatsAppAccount? account, CancellationToken cancellationToken)
    {
        account = client.Account(account);

        await client.SendAsync(method, $"{MetaGraphClient.Segment(account.Id)}/subscribed_apps",
            client.Token(account.AccessToken), null, cancellationToken).ConfigureAwait(false);
    }
}
