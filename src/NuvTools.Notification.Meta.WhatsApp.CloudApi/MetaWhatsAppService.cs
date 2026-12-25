using System.Net.Http.Headers;
using System.Text.Json.Nodes;

namespace NuvTools.Notification.Meta.WhatsApp.CloudApi;

/// <summary>
/// Meta WhatsApp Business Platform (Cloud API) implementation of <see cref="IWhatsAppService"/>.
/// </summary>
internal sealed class MetaWhatsAppService(MetaGraphClient client) : IWhatsAppService
{
    /// <inheritdoc/>
    public async Task<WhatsAppSendResult> SendAsync(WhatsAppMessage message, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(message);

        var sender = client.Sender(message.From);

        var response = await client.PostAsync($"{MetaGraphClient.Segment(sender.Id)}/messages", client.Token(sender.AccessToken),
            MessagePayload.Build(message, sender), cancellationToken).ConfigureAwait(false);

        var sent = response.Objects("messages").FirstOrDefault();

        return sent?.Text("id") is string id
            ? new WhatsAppSendResult(id, sent.Text("message_status"))
            : throw new MetaWhatsAppException("The Meta WhatsApp API returned no message identifier.");
    }

    /// <inheritdoc/>
    public async Task MarkAsReadAsync(string messageId, WhatsAppSender? sender = null, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(messageId);

        sender = client.Sender(sender);

        await client.PostAsync($"{MetaGraphClient.Segment(sender.Id)}/messages", client.Token(sender.AccessToken), new JsonObject
        {
            ["messaging_product"] = "whatsapp",
            ["status"] = "read",
            ["message_id"] = messageId
        }, cancellationToken).ConfigureAwait(false);
    }

    /// <inheritdoc/>
    public async Task<string> UploadMediaAsync(WhatsAppFile file, WhatsAppSender? sender = null, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(file);

        sender = client.Sender(sender);

        var content = new ByteArrayContent(file.Content);
        content.Headers.ContentType = MediaTypeHeaderValue.Parse(file.ContentType);

        using var form = new MultipartFormDataContent
        {
            { new StringContent("whatsapp"), "messaging_product" },
            { new StringContent(file.ContentType), "type" },
            { content, "file", file.FileName ?? "file" }
        };

        var response = await client.SendAsync(HttpMethod.Post, $"{MetaGraphClient.Segment(sender.Id)}/media",
            client.Token(sender.AccessToken), form, cancellationToken).ConfigureAwait(false);

        return response.Text("id") ?? throw new MetaWhatsAppException("The Meta WhatsApp API returned no media identifier.");
    }

    /// <inheritdoc/>
    public async Task<WhatsAppFile> DownloadMediaAsync(string mediaId, WhatsAppSender? sender = null, CancellationToken cancellationToken = default)
    {
        sender = client.Sender(sender);
        var token = client.Token(sender.AccessToken);

        var media = await client.SendAsync(HttpMethod.Get,
            $"{MetaGraphClient.Segment(mediaId)}?phone_number_id={MetaGraphClient.Segment(sender.Id)}", token, null, cancellationToken).ConfigureAwait(false);

        // The token goes with the download, so it only follows an encrypted address.
        if (!Uri.TryCreate(media.Text("url"), UriKind.Absolute, out var address) || address.Scheme != Uri.UriSchemeHttps)
            throw new MetaWhatsAppException("The Meta WhatsApp API returned no valid address for the media.");

        var (content, contentType) = await client.DownloadAsync(address, token, cancellationToken).ConfigureAwait(false);

        return new WhatsAppFile(content, media.Text("mime_type") ?? contentType ?? "application/octet-stream");
    }
}
