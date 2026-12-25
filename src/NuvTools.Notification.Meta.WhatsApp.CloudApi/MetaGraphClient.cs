using Microsoft.Extensions.Options;
using NuvTools.Notification.Meta.WhatsApp.CloudApi.Configuration;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace NuvTools.Notification.Meta.WhatsApp.CloudApi;

/// <summary>
/// The one place that talks to the Graph API: credentials, errors and response parsing.
/// </summary>
internal sealed class MetaGraphClient(HttpClient httpClient, IOptions<MetaWhatsAppConfigurationSection> options)
{
    public MetaWhatsAppConfigurationSection Configuration { get; } = options.Value;

    public WhatsAppSender Sender(WhatsAppSender? sender) =>
        sender ?? new WhatsAppSender(Required(Configuration.From, nameof(Configuration.From)));

    public WhatsAppAccount Account(WhatsAppAccount? account) =>
        account ?? new WhatsAppAccount(Required(Configuration.AccountId, nameof(Configuration.AccountId)));

    public string Token(string? accessToken) =>
        string.IsNullOrWhiteSpace(accessToken) ? Required(Configuration.AccessToken, nameof(Configuration.AccessToken)) : accessToken;

    public Task<JsonObject> PostAsync(string path, string token, JsonObject? body, CancellationToken cancellationToken) =>
        SendAsync(HttpMethod.Post, path, token,
            body is null ? null : new StringContent(body.ToJsonString(), Encoding.UTF8, "application/json"), cancellationToken);

    public async Task<JsonObject> SendAsync(HttpMethod method, string path, string? token, HttpContent? content, CancellationToken cancellationToken)
    {
        using var request = new HttpRequestMessage(method, path) { Content = content };

        if (token is not null)
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);

        using var response = await httpClient.SendAsync(request, cancellationToken).ConfigureAwait(false);
        var text = await response.Content.ReadAsStringAsync(cancellationToken).ConfigureAwait(false);

        if (!response.IsSuccessStatusCode)
            throw Error(response, text);

        // The body is left out of the message: the answer of the code exchange is a credential.
        return Parse(text) ?? throw new MetaWhatsAppException("The Meta WhatsApp API returned an unexpected response.");
    }

    public async Task<(byte[] Content, string? ContentType)> DownloadAsync(Uri address, string token, CancellationToken cancellationToken)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, address);
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);

        using var response = await httpClient.SendAsync(request, cancellationToken).ConfigureAwait(false);

        if (!response.IsSuccessStatusCode)
            throw Error(response, await response.Content.ReadAsStringAsync(cancellationToken).ConfigureAwait(false));

        return (await response.Content.ReadAsByteArrayAsync(cancellationToken).ConfigureAwait(false),
                response.Content.Headers.ContentType?.MediaType);
    }

    public static string Segment(string value)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(value);
        return Uri.EscapeDataString(value);
    }

    public static string Required(string? value, string name) =>
        string.IsNullOrWhiteSpace(value)
            ? throw new MetaWhatsAppException($"MetaWhatsApp:{name} is not configured.")
            : value;

    private static JsonObject? Parse(string text)
    {
        try
        {
            return JsonNode.Parse(text) as JsonObject;
        }
        catch (JsonException)
        {
            return null;
        }
    }

    private static MetaWhatsAppException Error(HttpResponseMessage response, string text)
    {
        var error = Parse(text)?["error"] as JsonObject;

        return new MetaWhatsAppException(
            response.StatusCode,
            error?.Integer("code"),
            (error?["error_data"] as JsonObject)?.Text("details") ?? error?.Text("message"),
            error?.Text("fbtrace_id"),
            text);
    }
}
