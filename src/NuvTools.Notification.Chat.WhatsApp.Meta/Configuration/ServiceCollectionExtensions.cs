using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Http.Resilience;
using Microsoft.Extensions.Options;
using NuvTools.Notification.Chat.Configuration;
using System.Net;

namespace NuvTools.Notification.Chat.WhatsApp.Meta.Configuration;

/// <summary>
/// Provides extension methods for configuring the Meta WhatsApp services in the dependency injection container.
/// </summary>
public static class ServiceCollectionExtensions
{
    /// <summary>
    /// Name of the registered <see cref="HttpClient"/>.
    /// </summary>
    public const string HttpClientName = "MetaWhatsApp";

    /// <summary>
    /// The default resilience policy applied to the Meta client: 2 retries with 1s delay, 60s per-attempt
    /// timeout, 120s circuit-breaker sampling, 150s total request timeout.
    /// </summary>
    /// <remarks>
    /// Only a request that certainly was not processed is repeated: one refused with 429, or one whose
    /// connection was never made. The API has no idempotency key, so repeating after a timeout or a 5xx
    /// could send the same message twice. A 429 does not count against the circuit breaker, because it is
    /// the limit of one sender and the circuit is shared by all of them.
    /// </remarks>
    public static readonly Action<HttpStandardResilienceOptions> DefaultResilience = options =>
    {
        options.Retry.MaxRetryAttempts = 2;
        options.Retry.Delay = TimeSpan.FromSeconds(1);
        options.Retry.ShouldHandle = args => ValueTask.FromResult(
            args.Outcome.Result?.StatusCode == HttpStatusCode.TooManyRequests || NeverConnected(args.Outcome.Exception));
        options.AttemptTimeout.Timeout = TimeSpan.FromSeconds(60);
        options.CircuitBreaker.SamplingDuration = TimeSpan.FromSeconds(120);
        options.CircuitBreaker.ShouldHandle = args => ValueTask.FromResult(
            args.Outcome.Exception is HttpRequestException || args.Outcome.Result?.StatusCode >= HttpStatusCode.InternalServerError);
        options.TotalRequestTimeout.Timeout = TimeSpan.FromSeconds(150);
    };

    /// <summary>
    /// Registers and configures the Meta WhatsApp services for options-based dependency injection.
    /// </summary>
    /// <param name="services">
    /// The <see cref="IServiceCollection"/> to which the services will be added.
    /// </param>
    /// <param name="configuration">
    /// The application <see cref="IConfiguration"/> instance containing the Meta WhatsApp configuration section.
    /// </param>
    /// <param name="sectionName">
    /// The configuration section name to bind. Defaults to <c>"ChatWhatsAppMeta"</c>.
    /// </param>
    /// <param name="configureResilience">
    /// Optional delegate to customize the resilience pipeline. Defaults to <see cref="DefaultResilience"/>.
    /// </param>
    /// <returns>
    /// The updated <see cref="IServiceCollection"/> instance, enabling method chaining.
    /// </returns>
    /// <remarks>
    /// Registers <see cref="IChatService"/> and <see cref="IChatWebhookService"/>, so what sends and receives
    /// depends only on the NuvTools.Notification.Chat abstraction, and the two services that administer a
    /// WhatsApp account at Meta: <see cref="IMetaWhatsAppTemplateService"/> and <see cref="IMetaWhatsAppAccountService"/>.
    /// </remarks>
    public static IServiceCollection AddMetaWhatsApp(
                   this IServiceCollection services,
                   IConfiguration configuration,
                   string sectionName = "ChatWhatsAppMeta",
                   Action<HttpStandardResilienceOptions>? configureResilience = null)
    {
        services.AddChatConfiguration<MetaWhatsAppConfigurationSection>(configuration, sectionName);

        services.AddHttpClient<MetaGraphClient>(HttpClientName, (serviceProvider, client) =>
        {
            var section = serviceProvider.GetRequiredService<IOptions<MetaWhatsAppConfigurationSection>>().Value;

            var baseUrl = string.IsNullOrWhiteSpace(section.BaseUrl) ? MetaWhatsAppConfigurationSection.DefaultBaseUrl : section.BaseUrl;
            var version = string.IsNullOrWhiteSpace(section.ApiVersion) ? MetaWhatsAppConfigurationSection.DefaultApiVersion : section.ApiVersion;

            client.BaseAddress = new Uri($"{baseUrl.TrimEnd('/')}/{version.Trim('/')}/");
            client.Timeout = Timeout.InfiniteTimeSpan; // The resilience pipeline owns the timeouts.
        })
        // The default loggers write the request address, and the one that exchanges a code carries the app secret.
        .RemoveAllLoggers()
        .AddStandardResilienceHandler(configureResilience ?? DefaultResilience);

        services.AddTransient<IChatService, MetaWhatsAppService>();
        services.AddTransient<IMetaWhatsAppTemplateService, MetaWhatsAppTemplateService>();
        services.AddTransient<IMetaWhatsAppAccountService, MetaWhatsAppAccountService>();
        services.AddSingleton<IChatWebhookService, MetaWhatsAppWebhookService>();

        return services;
    }

    private static bool NeverConnected(Exception? exception) =>
        exception is HttpRequestException { HttpRequestError: HttpRequestError.ConnectionError or HttpRequestError.NameResolutionError };
}
