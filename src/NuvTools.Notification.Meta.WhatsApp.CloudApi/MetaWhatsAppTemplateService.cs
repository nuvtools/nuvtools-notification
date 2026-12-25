using System.Text.Json.Nodes;

namespace NuvTools.Notification.Meta.WhatsApp.CloudApi;

/// <summary>
/// Meta WhatsApp Business Platform implementation of <see cref="IWhatsAppTemplateService"/>.
/// </summary>
internal sealed class MetaWhatsAppTemplateService(MetaGraphClient client) : IWhatsAppTemplateService
{
    private const int PageSize = 100;

    /// <inheritdoc/>
    public async Task<WhatsAppTemplateInfo> CreateAsync(WhatsAppTemplateDefinition template, WhatsAppAccount? account = null, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(template);

        account = client.Account(account);

        var response = await client.PostAsync(Path(account), client.Token(account.AccessToken), TemplatePayload.Build(template), cancellationToken).ConfigureAwait(false);

        return new WhatsAppTemplateInfo(
            response.Text("id") ?? throw new MetaWhatsAppException("The Meta WhatsApp API returned no template identifier."),
            template.Name,
            template.Language,
            response.Text("status") ?? "PENDING",
            response.Text("category"));
    }

    /// <inheritdoc/>
    public async Task<IReadOnlyList<WhatsAppTemplateInfo>> ListAsync(WhatsAppAccount? account = null, CancellationToken cancellationToken = default)
    {
        account = client.Account(account);

        var token = client.Token(account.AccessToken);
        var templates = new List<WhatsAppTemplateInfo>();
        string? after = null;

        do
        {
            var path = $"{Path(account)}?fields=id,name,language,status,category&limit={PageSize}";

            if (after is not null)
                path += $"&after={Uri.EscapeDataString(after)}";

            var response = await client.SendAsync(HttpMethod.Get, path, token, null, cancellationToken).ConfigureAwait(false);

            templates.AddRange(response.Objects("data").Select(item => new WhatsAppTemplateInfo(
                item.Text("id") ?? string.Empty,
                item.Text("name") ?? string.Empty,
                item.Text("language") ?? string.Empty,
                item.Text("status") ?? string.Empty,
                item.Text("category"))));

            // The last page still has a cursor; only "next" says there is another one.
            var paging = response.Object("paging");
            after = paging?.Text("next") is null ? null : paging.Object("cursors")?.Text("after");
        }
        while (after is not null);

        return templates;
    }

    /// <inheritdoc/>
    public async Task DeleteAsync(string name, string? templateId = null, WhatsAppAccount? account = null, CancellationToken cancellationToken = default)
    {
        account = client.Account(account);

        var path = $"{Path(account)}?name={MetaGraphClient.Segment(name)}";

        // An empty identifier must not quietly turn into "every language".
        if (templateId is not null)
            path += $"&hsm_id={MetaGraphClient.Segment(templateId)}";

        await client.SendAsync(HttpMethod.Delete, path, client.Token(account.AccessToken), null, cancellationToken).ConfigureAwait(false);
    }

    private static string Path(WhatsAppAccount account) => $"{MetaGraphClient.Segment(account.Id)}/message_templates";
}
