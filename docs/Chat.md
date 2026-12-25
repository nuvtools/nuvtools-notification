# Chat

Chat libraries behind one contract for every channel: WhatsApp today, and Telegram, Discord, Slack or
Microsoft Teams when their packages exist.

## Libraries

| Library | Type | Description |
|---------|------|-------------|
| **NuvTools.Notification.Chat** | Abstraction | `IChatService` and `IChatWebhookService`, with their models. Knows no channel. |
| **NuvTools.Notification.Chat.WhatsApp.Meta** | Implementation | WhatsApp through Meta's Cloud API (Graph API), called directly over HTTP. |

What sends and receives messages references **only** `NuvTools.Notification.Chat`. The implementation package
is referenced by the composition root and by the code that administers a WhatsApp account at Meta
([templates](#templates) and [customer accounts](#connecting-a-customers-account)), which no other channel has.

## Installation

```bash
dotnet add package NuvTools.Notification.Chat
```

Then, in the composition root:

```bash
dotnet add package NuvTools.Notification.Chat.WhatsApp.Meta
```

```csharp
services.AddMetaWhatsApp(configuration);
```

## Sending

```csharp
var result = await chat.SendAsync(new ChatMessage(
    ChatRecipient.FromPhoneNumber("+55 11 99999-8888"),
    new ChatTemplate("appointment_confirmation", "pt_BR")
    {
        Body = [new("Maria"), new("10:00")],
        Buttons = [new(0, ChatTemplateButtonType.Reply, "confirm-7")]
    })
{
    From = sender,
    CallbackData = "appointment-7"
});
```

| Content | Use |
|---------|-----|
| `ChatText` | Free text. |
| `ChatButtons` | Free text with answer buttons. |
| `ChatMedia` | Picture, document, audio or video, from a file, a public address or a file the provider already has. |
| `ChatTemplate` | A text approved by the provider, with header, variables and buttons. |

- `ChatRecipient.FromPhoneNumber` is for channels that reach people by phone; `FromId` takes the channel's own
  identifier of a person, group or conversation.
- A phone number must be international. One without `+` and country code is refused, because a provider may
  assume the sender's country and deliver the message to somebody else.
- For a private file, use `ChatMedia.FromFile` instead of putting it on a public address. The result's `MediaId`
  sends the same file again without another upload.
- `SendAsync` returning means the provider accepted the message, not that it was delivered. Delivery arrives by
  webhook.
- What a channel does not have throws `NotSupportedException`; it is never silently left out.
- A provider's refusal is a `ChatException`, with `ErrorCode` and `IsTransient`.

### One sender, or one per customer

A product that sends from its own number or bot only fills the configuration. A product whose customers connect
their own passes the sender in each call, and the same registration serves all of them:

```csharp
var sender = new ChatSender(customer.SenderId) { AccessToken = customer.AccessToken };
```

A sender given without a token uses the configured one.

### Several channels

Each package registers its own `IChatService` and `IChatWebhookService`. Receive all of them and pick by name:

```csharp
public class Notifier(IEnumerable<IChatService> channels)
{
    public Task SendAsync(string channel, ChatMessage message) =>
        channels.Single(service => service.Channel == channel).SendAsync(message);
}
```

## Receiving

One endpoint serves every channel and every connected account; `SenderId` and `AccountId` say whose each item is.

```csharp
app.MapMethods("/webhooks/{channel}", ["GET", "POST"], async (
    string channel, HttpRequest request, IEnumerable<IChatWebhookService> webhooks, CancellationToken cancellationToken) =>
{
    var webhook = webhooks.FirstOrDefault(item => string.Equals(item.Channel, channel, StringComparison.OrdinalIgnoreCase));

    if (webhook is null)
        return Results.NotFound();

    using var buffer = new MemoryStream();
    await request.Body.CopyToAsync(buffer, cancellationToken);

    var result = await webhook.ReceiveAsync(new ChatWebhookRequest(request.Method, buffer.ToArray())
    {
        Headers = request.Headers.ToDictionary(item => item.Key, item => item.Value.ToString()),
        Query = request.Query.ToDictionary(item => item.Key, item => item.Value.ToString())
    }, cancellationToken);

    if (!result.IsAccepted)
        return Results.StatusCode(403);

    // result.Notification.Messages: what people sent; ButtonId holds the value of a tapped button
    // result.Notification.Statuses: sent, delivered, read or failed, with your CallbackData

    return result.Answer is null ? Results.Ok() : Results.Text(result.Answer, result.AnswerContentType);
}).AllowAnonymous();
```

- `ReceiveAsync` checks the signature and answers the request that confirms the address. Give it the bytes as
  received: a body that was read as an object and serialized again does not match the signature.
- Providers repeat a request that was not answered with 200 (Meta, for up to 7 days). Store the notification,
  answer, and process it afterwards; the same item handled twice must have no effect.
- `message.ToRecipient()` answers in the conversation the message came from.

## WhatsApp through Meta

### Configuration

Section `ChatWhatsAppMeta`. Every setting can be overridden by an environment variable
(`ChatWhatsAppMeta__AppSecret=...`).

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

### Rules of the channel

- `Channel` is `WhatsApp`. A `ChatSender.Id` is a phone number ID.
- Only a `ChatTemplate` starts a conversation. The other contents are delivered within 24 hours of the person's
  last message.
- `ChatButtons` takes from one to three buttons. An audio takes no caption.
- A person can hide their number behind a user name. `ChatContact.PhoneNumber` is then `null` and only `Id`
  identifies them.
- The person must have agreed to receive messages from the business. Recording that is up to the application.
- The notification is a `MetaWhatsAppNotification`, whose `Templates` has the approvals and rejections.

### Templates

`IMetaWhatsAppTemplateService`:

```csharp
await templates.CreateAsync(new MetaWhatsAppTemplateDefinition(
    "appointment_confirmation", "pt_BR", MetaWhatsAppTemplateCategory.Utility, "Olá {{1}}, seu horário é às {{2}}.")
{
    BodyExamples = [new("Maria"), new("10:00")],
    Buttons = [new(MetaWhatsAppTemplateButtonType.QuickReply, "Confirmar")]
}, account);
```

`ListAsync` returns every template with its status, and `DeleteAsync` removes one. Templates belong to one
account, so each connected customer needs its own. Creating a template with a media header or of the
authentication category is not supported; create it in WhatsApp Manager. Sending with a media header is.

### Connecting a customer's account

`IMetaWhatsAppAccountService`. After the customer finishes Meta's Embedded Signup in the browser, the page has a code, the account ID and
the phone number ID. On the server:

```csharp
var token = await accounts.ExchangeCodeAsync(code);                       // store it encrypted
await accounts.SubscribeAsync(new MetaWhatsAppAccount(accountId) { AccessToken = token });
await accounts.RegisterPhoneNumberAsync(pin, new ChatSender(phoneNumberId) { AccessToken = token });
```

Skip the registration for a number the customer keeps using in the WhatsApp Business app. Connecting
accounts of other businesses requires Meta's approval of the app (advanced access).

### Errors and retries

Meta's refusals surface as `MetaWhatsAppException`, a `ChatException` that adds `StatusCode` and `TraceId`:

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
