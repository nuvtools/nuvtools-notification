using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using NuvTools.Notification.Chat.WhatsApp.Meta.Configuration;
using System.Net;
using System.Text;
using System.Text.Json.Nodes;

namespace NuvTools.Notification.Chat.WhatsApp.Meta.Tests;

/// <summary>
/// Stands in for the Graph API behind the real registration, resilience pipeline included.
/// </summary>
internal sealed class FakeMeta : HttpMessageHandler
{
    private readonly Queue<Func<HttpResponseMessage>> _answers = new();
    private readonly ServiceProvider _services;

    public FakeMeta(params (string Key, string? Value)[] overrides)
    {
        var settings = new Dictionary<string, string?>
        {
            ["ChatWhatsAppMeta:From"] = "111",
            ["ChatWhatsAppMeta:AccountId"] = "222",
            ["ChatWhatsAppMeta:AccessToken"] = "default-token",
            ["ChatWhatsAppMeta:AppId"] = "app",
            ["ChatWhatsAppMeta:AppSecret"] = "secret",
            ["ChatWhatsAppMeta:WebhookVerifyToken"] = "verify"
        };

        foreach (var (key, value) in overrides)
            settings[$"ChatWhatsAppMeta:{key}"] = value;

        var services = new ServiceCollection();
        services.AddMetaWhatsApp(new ConfigurationBuilder().AddInMemoryCollection(settings).Build(), configureResilience: options =>
        {
            ServiceCollectionExtensions.DefaultResilience(options);
            options.Retry.Delay = TimeSpan.FromMilliseconds(1);
        });
        services.AddHttpClient(ServiceCollectionExtensions.HttpClientName).ConfigurePrimaryHttpMessageHandler(() => this);
        _services = services.BuildServiceProvider(validateScopes: true);
    }

    public List<(string Method, string Url, string? Token, string Body)> Requests { get; } = [];

    public JsonNode Body => JsonNode.Parse(Requests[^1].Body)!;

    public T Get<T>() where T : notnull => _services.GetRequiredService<T>();

    public FakeMeta Answers(string json, HttpStatusCode status = HttpStatusCode.OK)
    {
        _answers.Enqueue(() => new HttpResponseMessage(status) { Content = new StringContent(json, Encoding.UTF8, "application/json") });
        return this;
    }

    public FakeMeta Throws(Exception exception)
    {
        _answers.Enqueue(() => throw exception);
        return this;
    }

    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        Requests.Add((request.Method.Method, request.RequestUri!.AbsoluteUri, request.Headers.Authorization?.Parameter,
            request.Content is null ? string.Empty : await request.Content.ReadAsStringAsync(cancellationToken)));

        return _answers.Dequeue()();
    }
}
