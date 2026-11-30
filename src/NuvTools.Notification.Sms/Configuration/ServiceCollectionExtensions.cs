using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace NuvTools.Notification.Sms.Configuration;

/// <summary>
/// Provides extension methods for configuring SMS-related services in the dependency injection container.
/// </summary>
public static class ServiceCollectionExtensions
{
    /// <summary>
    /// Registers and configures an SMS configuration section for options-based dependency injection.
    /// </summary>
    /// <typeparam name="T">
    /// The configuration class to bind, either <see cref="SmsConfigurationSection"/> or a provider specific
    /// class derived from it.
    /// </typeparam>
    /// <param name="services">
    /// The <see cref="IServiceCollection"/> to which the configuration will be added.
    /// </param>
    /// <param name="configuration">
    /// The application <see cref="IConfiguration"/> instance containing the SMS configuration section.
    /// </param>
    /// <param name="sectionName">
    /// The configuration section name to bind. Defaults to <c>"Sms"</c>.
    /// </param>
    /// <returns>
    /// The updated <see cref="IServiceCollection"/> instance, enabling method chaining.
    /// </returns>
    /// <remarks>
    /// This method binds the specified configuration section to the <typeparamref name="T"/> options class,
    /// allowing it to be injected via <c>IOptions&lt;T&gt;</c> throughout the application.
    /// </remarks>
    public static IServiceCollection AddSmsConfiguration<T>(
                   this IServiceCollection services,
                   IConfiguration configuration, string sectionName = "Sms") where T : SmsConfigurationSection
    {
        services.Configure<T>(configuration.GetSection(sectionName));
        return services;
    }
}
