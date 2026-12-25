# WhatsApp

WhatsApp libraries providing a clean abstraction over the WhatsApp Business Platform.

## Libraries

| Library | Type | Description |
|---------|------|-------------|
| **NuvTools.Notification.Meta.WhatsApp** | Abstraction | `IWhatsAppService`, `IWhatsAppWebhookService`, `IWhatsAppTemplateService` and `IWhatsAppAccountService`, with their models. |
| **NuvTools.Notification.Meta.WhatsApp.CloudApi** | Implementation | Meta's Cloud API (Graph API), called directly over HTTP. |

The application layer references **only** `NuvTools.Notification.Meta.WhatsApp`. The implementation package is
referenced exclusively by the composition root.

## Installation

```bash
dotnet add package NuvTools.Notification.Meta.WhatsApp
```

Then, in the composition root:

```bash
dotnet add package NuvTools.Notification.Meta.WhatsApp.CloudApi
```

```csharp
services.AddMetaWhatsApp(configuration);
```

## Configuration

Section `MetaWhatsApp`. Every setting can be overridden by an environment variable
(`MetaWhatsApp__AppSecret=...`).

| Property | Default | Needed for |
|----------|---------|------------|
| `From` | `null` | The default sender: the **phone number ID** shown by Meta, not the number itself. |
| `AccessToken` | `null` | The default access token, from a system user. |
| `AccountId` | `null` | The default WhatsApp business account (messaging account), for templates and subscriptions. |
| `AppSecret` | `null` | Validating webhooks and connecting customer accounts. |
| `WebhookVerifyToken` | `null` | Confirming the webhook address. A text you choose. |
| `AppId` | `null` | Connecting customer accounts. |
| `ApiVersion` | `v26.0` | The Graph API version. |
| `BaseUrl` | `https://graph.facebook.com/` | |

`AccessToken` and `AppSecret` are credentials: keep them in a secret store. A setting that is missing is
reported by name only when something needs it.

### One number, or one per customer

A product that sends from its own number only fills the configuration. A product whose customers connect
their own numbers passes the sender in each call, and the same registration serves all of them:

```csharp
var sender = new WhatsAppSender(customer.PhoneNumberId) { AccessToken = customer.AccessToken };
```

A sender given without a token uses the configured one.

## Sending

```csharp
var result = await whatsApp.SendAsync(new WhatsAppMessage(
    WhatsAppRecipient.FromPhoneNumber("+55 11 99999-8888"),
    new WhatsAppTemplate("appointment_confirmation", "pt_BR")
    {
        Body = [new("Maria"), new("10:00")],
        Buttons = [new(0, WhatsAppTemplateButtonType.QuickReply, "confirm-7")]
    })
{
    From = sender,
    CallbackData = "appointment-7"
});
```

| Content | Use |
|---------|-----|
| `WhatsAppTemplate` | An approved template, with text or media header, variables and buttons. The only content that starts a conversation. |
| `WhatsAppText` | Free text, within 24 hours of the person's last message. |
| `WhatsAppButtons` | Free text with one to three answer buttons, within the same 24 hours. |
| `WhatsAppMedia` | Picture, document, audio or video, within the same 24 hours. |

- The number must be international. One without `+` and country code is refused, because Meta would assume
  the sender's country and could deliver the message to somebody else.
- For a private file, upload it (`UploadMediaAsync`) and send `WhatsAppMedia.FromId`, instead of putting it
  on a public address.
- `SendAsync` returning means Meta accepted the message, not that it was delivered. Delivery arrives by webhook.
- The person must have agreed to receive messages from the business. Recording that is up to the application.

## Receiving

One webhook address serves every connected account; `SenderId` and `AccountId` say whose each item is.

```csharp
[HttpGet("webhook"), AllowAnonymous]
public IActionResult Confirm(
    [FromQuery(Name = "hub.mode")] string? mode,
    [FromQuery(Name = "hub.verify_token")] string? token,
    [FromQuery(Name = "hub.challenge")] string? challenge) =>
    webhook.ConfirmSubscription(mode, token, challenge) is { } answer ? Content(answer) : StatusCode(403);

[HttpPost("webhook"), AllowAnonymous]
public async Task<IActionResult> ReceiveAsync(CancellationToken cancellationToken)
{
    using var buffer = new MemoryStream();
    await Request.Body.CopyToAsync(buffer, cancellationToken);
    var body = buffer.ToArray();

    if (!webhook.IsValidRequest(Request.Headers["X-Hub-Signature-256"], body))
        return StatusCode(403);

    var notification = webhook.Read(body);

    // notification.Messages:  what people sent; ButtonId holds the value of a tapped button
    // notification.Statuses:  sent, delivered, read or failed, with your CallbackData
    // notification.Templates: approvals and rejections

    return Ok();
}
```

- Validate the bytes as received. A body that was read as an object and serialized again does not match.
- Meta repeats a request that was not answered with 200, for up to 7 days. Store the notification, answer,
  and process it afterwards; the same item handled twice must have no effect.
- A person can hide their number behind a user name. `WhatsAppContact.PhoneNumber` is then `null` and only
  `UserId` identifies them. `ToRecipient()` answers either way.

## Templates

```csharp
await templates.CreateAsync(new WhatsAppTemplateDefinition(
    "appointment_confirmation", "pt_BR", WhatsAppTemplateCategory.Utility, "Olá {{1}}, seu horário é às {{2}}.")
{
    BodyExamples = [new("Maria"), new("10:00")],
    Buttons = [new(WhatsAppTemplateButtonType.QuickReply, "Confirmar")]
}, account);
```

`ListAsync` returns every template with its status, and `DeleteAsync` removes one. Templates belong to one
account, so each connected customer needs its own. Creating a template with a media header or of the
authentication category is not supported; create it in WhatsApp Manager. Sending with a media header is.

## Connecting a customer's account

After the customer finishes Meta's Embedded Signup in the browser, the page has a code, the account ID and
the phone number ID. On the server:

```csharp
var token = await accounts.ExchangeCodeAsync(code);                       // store it encrypted
await accounts.SubscribeAsync(new WhatsAppAccount(accountId) { AccessToken = token });
await accounts.RegisterPhoneNumberAsync(pin, new WhatsAppSender(phoneNumberId) { AccessToken = token });
```

Skip the registration for a number the customer keeps using in the WhatsApp Business app. Connecting
accounts of other businesses requires Meta's approval of the app (advanced access).

## Errors and retries

Meta's refusals surface as `MetaWhatsAppException`, with `ErrorCode`, `TraceId` and `IsTransient`:

| Code | Meaning |
|------|---------|
| 190 | The access token expired or was revoked: the customer must connect again. |
| 131047 | The 24 hours are over: send a template. |
| 132001 | The template does not exist in that language or is not approved. |
| 4, 80007, 130429, 131056 | A limit that passes with time (`IsTransient`): send again later. |

Only a request that certainly was not processed is repeated automatically: refused with 429, or never
connected. The API has no idempotency key, so repeating after a timeout or a 5xx could send the same message
twice. Replace the policy with the `configureResilience` argument of `AddMetaWhatsApp`.

The HTTP client's default logs are off, because the address used to exchange a code carries the app secret.
