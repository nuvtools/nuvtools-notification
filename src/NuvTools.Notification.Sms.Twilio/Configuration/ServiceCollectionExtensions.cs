using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using NuvTools.Notification.Sms.Configuration;

namespace NuvTools.Notification.Sms.Twilio.Configuration;

/// <summary>
/// Provides extension methods for configuring the Twilio SMS services in the dependency injection container.
/// </summary>
public static class ServiceCollectionExtensions
{
    /// <summary>
    /// Registers and configures the Twilio SMS service for options-based dependency injection.
    /// </summary>
    /// <param name="services">
    /// The <see cref="IServiceCollection"/> to which the services will be added.
    /// </param>
    /// <param name="configuration">
    /// The application <see cref="IConfiguration"/> instance containing the Twilio SMS configuration section.
    /// </param>
    /// <param name="sectionName">
    /// The configuration section name to bind. Defaults to <c>"SmsTwilio"</c>.
    /// </param>
    /// <returns>
    /// The updated <see cref="IServiceCollection"/> instance, enabling method chaining.
    /// </returns>
    /// <remarks>
    /// This method binds the specified configuration section to <see cref="TwilioSmsConfigurationSection"/>
    /// and registers <see cref="TwilioSmsService"/> as both <see cref="ISmsService"/> and
    /// <see cref="ITwilioSmsService"/>, so the application layer can depend on the abstraction or
    /// access Twilio-specific features like webhook validation.
    /// </remarks>
    public static IServiceCollection AddTwilioSms(
                   this IServiceCollection services,
                   IConfiguration configuration,
                   string sectionName = "SmsTwilio")
    {
        services.AddSmsConfiguration<TwilioSmsConfigurationSection>(configuration, sectionName);
        services.AddSingleton<TwilioSmsService>();
        services.AddSingleton<ISmsService>(sp => sp.GetRequiredService<TwilioSmsService>());
        services.AddSingleton<ITwilioSmsService>(sp => sp.GetRequiredService<TwilioSmsService>());
        return services;
    }
}
