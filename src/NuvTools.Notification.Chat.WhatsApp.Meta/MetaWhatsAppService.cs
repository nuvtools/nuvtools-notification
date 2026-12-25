using System.Net.Http.Headers;
using System.Text.Json.Nodes;

namespace NuvTools.Notification.Chat.WhatsApp.Meta;

/// <summary>
/// Meta WhatsApp Business Platform (Cloud API) implementation of <see cref="IChatService"/>.
/// </summary>
internal sealed class MetaWhatsAppService(MetaGraphClient client) : IChatService
{
    /// <summary>
    /// The name of the channel, whoever the provider is.
    /// </summary>
    public const string ChannelName = "WhatsApp";

    /// <inheritdoc/>
    public string Channel => ChannelName;

    /// <inheritdoc/>
    public async Task<ChatSendResult> SendAsync(ChatMessage message, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(message);

        var sender = client.Sender(message.From);
        var token = client.Token(sender.AccessToken);

        // Built before the upload, so a message that would be refused never uploads its file.
        var payload = MessagePayload.Build(message, sender);
        string? mediaId = null;

        if (((message.Content as ChatTemplate)?.HeaderMedia ?? message.Content as ChatMedia)?.File is { } file)
        {
            mediaId = await UploadAsync(file, sender, token, cancellationToken).ConfigureAwait(false);
            payload = MessagePayload.Build(message, sender, mediaId);
        }

        var response = await client.PostAsync($"{MetaGraphClient.Segment(sender.Id)}/messages", token, payload, cancellationToken).ConfigureAwait(false);
        var sent = response.Objects("messages").FirstOrDefault();

        return sent?.Text("id") is string id
            ? new ChatSendResult(id, sent.Text("message_status")) { MediaId = mediaId }
            : throw new MetaWhatsAppException("The Meta WhatsApp API returned no message identifier.");
    }

    /// <inheritdoc/>
    public async Task MarkAsReadAsync(ChatReceivedMessage message, ChatSender? sender = null, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(message);
        ArgumentException.ThrowIfNullOrWhiteSpace(message.Id);

        sender ??= new ChatSender(message.SenderId);

        await client.PostAsync($"{MetaGraphClient.Segment(sender.Id)}/messages", client.Token(sender.AccessToken), new JsonObject
        {
            ["messaging_product"] = "whatsapp",
            ["status"] = "read",
            ["message_id"] = message.Id
        }, cancellationToken).ConfigureAwait(false);
    }

    /// <inheritdoc/>
    public async Task<ChatFile> DownloadFileAsync(string fileId, ChatSender? sender = null, CancellationToken cancellationToken = default)
    {
        sender = client.Sender(sender);
        var token = client.Token(sender.AccessToken);

        var media = await client.SendAsync(HttpMethod.Get,
            $"{MetaGraphClient.Segment(fileId)}?phone_number_id={MetaGraphClient.Segment(sender.Id)}", token, null, cancellationToken).ConfigureAwait(false);

        // The token goes with the download, so it only follows an encrypted address.
        if (!Uri.TryCreate(media.Text("url"), UriKind.Absolute, out var address) || address.Scheme != Uri.UriSchemeHttps)
            throw new MetaWhatsAppException("The Meta WhatsApp API returned no valid address for the media.");

        var (content, contentType) = await client.DownloadAsync(address, token, cancellationToken).ConfigureAwait(false);

        return new ChatFile(content, media.Text("mime_type") ?? contentType ?? "application/octet-stream");
    }

    private async Task<string> UploadAsync(ChatFile file, ChatSender sender, string token, CancellationToken cancellationToken)
    {
        var content = new ByteArrayContent(file.Content);
        content.Headers.ContentType = MediaTypeHeaderValue.Parse(file.ContentType);

        using var form = new MultipartFormDataContent
        {
            { new StringContent("whatsapp"), "messaging_product" },
            { new StringContent(file.ContentType), "type" },
            { content, "file", file.FileName ?? "file" }
        };

        var response = await client.SendAsync(HttpMethod.Post, $"{MetaGraphClient.Segment(sender.Id)}/media",
            token, form, cancellationToken).ConfigureAwait(false);

        return response.Text("id") ?? throw new MetaWhatsAppException("The Meta WhatsApp API returned no media identifier.");
    }
}
