using Microsoft.Extensions.Options;
using NuvTools.Notification.Sms.Twilio.Configuration;
using Twilio.Clients;
using Twilio.Rest.Api.V2010.Account;
using Twilio.Security;
using Twilio.Types;

namespace NuvTools.Notification.Sms.Twilio;

/// <summary>
/// Twilio SDK implementation of <see cref="ISmsService"/> and <see cref="ITwilioSmsService"/>.
/// </summary>
/// <param name="options">The Twilio SMS configuration options.</param>
/// <remarks>
/// This service uses the Twilio SDK to send SMS messages and validate webhook signatures.
/// Register it through <see cref="Configuration.ServiceCollectionExtensions.AddTwilioSms"/>.
/// </remarks>
public class TwilioSmsService(IOptions<TwilioSmsConfigurationSection> options) : ITwilioSmsService
{
    private readonly TwilioSmsConfigurationSection _configuration = options.Value;

    private readonly Lazy<TwilioRestClient> _client = new(() =>
        new TwilioRestClient(
            Required(options.Value.AccountSid, nameof(TwilioSmsConfigurationSection.AccountSid)),
            Required(options.Value.AuthToken, nameof(TwilioSmsConfigurationSection.AuthToken))));

    /// <inheritdoc/>
    public async Task<SmsSendResult> SendAsync(SmsMessage smsMessage, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(smsMessage);

        var fromNumber = smsMessage.From ?? _configuration.From;

        if (string.IsNullOrWhiteSpace(fromNumber))
            throw new TwilioSmsException("The sender phone number must be specified in the message or in the configuration.");

        var message = await MessageResource.CreateAsync(
            to: new PhoneNumber(smsMessage.To),
            from: new PhoneNumber(fromNumber),
            body: smsMessage.Body,
            client: _client.Value).ConfigureAwait(false);

        return new SmsSendResult(message.Sid, message.Status?.ToString());
    }

    /// <inheritdoc/>
    public bool IsValidWebhookRequest(string? signature, IReadOnlyDictionary<string, string> formData)
    {
        if (string.IsNullOrEmpty(signature))
            return false;

        var authToken = Required(_configuration.AuthToken, nameof(TwilioSmsConfigurationSection.AuthToken));
        var webhookUrl = Required(_configuration.WebhookUrl, nameof(TwilioSmsConfigurationSection.WebhookUrl));

        var validator = new RequestValidator(authToken);
        return validator.Validate(webhookUrl, formData.ToDictionary(e => e.Key, e => e.Value), signature);
    }

    private static string Required(string? value, string name) =>
        string.IsNullOrWhiteSpace(value)
            ? throw new TwilioSmsException($"SmsTwilio:{name} is not configured.")
            : value;
}
