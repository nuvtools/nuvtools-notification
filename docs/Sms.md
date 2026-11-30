# SMS

SMS notification libraries providing a clean abstraction over SMS delivery providers.

## Libraries

| Library | Type | Description |
|---------|------|-------------|
| **NuvTools.Notification.Sms** | Abstraction | `ISmsService` abstraction with `SmsMessage` and `SmsSendResult` models. Provider-agnostic design for sending text messages. |
| **NuvTools.Notification.Sms.Twilio** | Implementation | Twilio SDK implementation with SMS sending and webhook signature validation via `ITwilioSmsService`. |

The application layer references **only** `NuvTools.Notification.Sms` and depends on `ISmsService`.
Implementation packages contain nothing but the provider service and its configuration, so they are
referenced exclusively by the composition root.

## Installation

```bash
dotnet add package NuvTools.Notification.Sms
```

Then, in the composition root:

```bash
dotnet add package NuvTools.Notification.Sms.Twilio
```

## Quick Start

### Sending SMS

```csharp
var smsMessage = new SmsMessage("+14155551234", "Your verification code is 123456")
{
    From = "+14155559999"  // Optional if configured in settings
};

var result = await smsService.SendAsync(smsMessage, cancellationToken);

Console.WriteLine(result.MessageId);  // Twilio Message SID
Console.WriteLine(result.Status);     // e.g., "queued", "sent"
```

### Webhook Signature Validation

For receiving SMS via Twilio webhooks, use `ITwilioSmsService` to validate incoming requests:

```csharp
public class SmsWebhookController(ITwilioSmsService twilioSms) : ControllerBase
{
    [HttpPost("webhook")]
    [AllowAnonymous]
    public async Task<IActionResult> ReceiveAsync()
    {
        var form = (await Request.ReadFormAsync())
            .ToDictionary(e => e.Key, e => e.Value.ToString());

        if (!twilioSms.IsValidWebhookRequest(Request.Headers["X-Twilio-Signature"], form))
            return StatusCode(403);

        // Process the SMS...
        var from = form["From"];
        var body = form["Body"];

        return Content("<?xml version=\"1.0\"?><Response></Response>", "text/xml");
    }
}
```

## Configuration

Each provider has its own configuration class deriving from `SmsConfigurationSection`, which holds only the
settings shared by every provider:

```
SmsConfigurationSection               (NuvTools.Notification.Sms)         From
└── TwilioSmsConfigurationSection     (…Sms.Twilio)                       AccountSid, AuthToken, WebhookUrl
```

Section names carry no dots (`SmsTwilio`) so every setting can be overridden by an environment
variable on Linux and Azure App Service, where a dot is not valid in a variable name:

```bash
SmsTwilio__AuthToken=...
```

### Common Properties

| Property | Default | Description |
|----------|---------|-------------|
| `From` | `null` | Default sender phone number in E.164 format, used when the message does not specify one. |

### appsettings.json

Twilio — section `SmsTwilio`:

```json
{
  "SmsTwilio": {
    "From": "+14155559999",
    "AccountSid": "ACxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxx",
    "AuthToken": "your-auth-token",
    "WebhookUrl": "https://yourdomain.com/api/sms/webhook"
  }
}
```

| Property | Default | Description |
|----------|---------|-------------|
| `AccountSid` | *(required)* | Twilio Account SID for authentication. |
| `AuthToken` | *(required)* | Twilio Auth Token for authentication and webhook signature validation. |
| `WebhookUrl` | `null` | The exact public URL configured in Twilio for webhook signature validation. Required only if using `IsValidWebhookRequest`. |

The `WebhookUrl` must match exactly what is configured in the Twilio console. It cannot be rebuilt from
the incoming request because reverse proxies and gateways may rewrite the host and path before the
request reaches your application.

### Dependency Injection Setup

The implementation package exposes a registration method that binds its section and registers the service:

```csharp
services.AddTwilioSms(configuration);    // NuvTools.Notification.Sms.Twilio
```

This registers:
- `TwilioSmsService` as a singleton
- `ISmsService` for general SMS sending
- `ITwilioSmsService` for Twilio-specific features (webhook validation)

The method accepts a `sectionName` argument when the configuration lives under a different key:

```csharp
services.AddTwilioSms(configuration, "Twilio");
```

## Interfaces

### ISmsService

The provider-agnostic interface for sending SMS:

```csharp
public interface ISmsService
{
    Task<SmsSendResult> SendAsync(SmsMessage smsMessage, CancellationToken cancellationToken = default);
}
```

### ITwilioSmsService

Extends `ISmsService` with Twilio-specific features:

```csharp
public interface ITwilioSmsService : ISmsService
{
    bool IsValidWebhookRequest(string? signature, IReadOnlyDictionary<string, string> formData);
}
```

Use `ITwilioSmsService` when you need webhook validation. For general SMS sending, depend on `ISmsService` to keep your application layer provider-agnostic.

## Error Handling

Provider failures surface as `TwilioSmsException`:

```csharp
try
{
    await smsService.SendAsync(message);
}
catch (TwilioSmsException ex)
{
    logger.LogError(ex, "Failed to send SMS");
}
```

Configuration errors (missing `AccountSid`, `AuthToken`, or `From`) also throw `TwilioSmsException` with a descriptive message.
