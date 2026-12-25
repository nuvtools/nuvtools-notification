# CLAUDE.md

This file provides guidance to Claude Code (claude.ai/code) when working with code in this repository.

## Project Overview

Modular .NET library framework for notification and messaging. Follows an **abstraction-implementation pattern** where each notification domain has an abstraction library defining interfaces and one or more infrastructure-specific implementation libraries.

## Build Commands

```bash
dotnet build NuvTools.Notification.slnx              # Build all projects
dotnet build src/NuvTools.Notification.Messaging/NuvTools.Notification.Messaging.csproj  # Build one project
dotnet build -c Release NuvTools.Notification.slnx    # Release build (generates NuGet packages)
```

Tests live in `tests/` (NUnit): `dotnet test NuvTools.Notification.slnx`. Only `Chat.WhatsApp.Meta` has them today.

## Architecture

### Notification Domains

| Domain | Abstraction | Implementation(s) |
|--------|------------|-------------------|
| **Messaging** | `NuvTools.Notification.Messaging` | `NuvTools.Notification.Messaging.Azure.ServiceBus` |
| **Mail** | `NuvTools.Notification.Mail` | `NuvTools.Notification.Mail.Smtp` (MailKit), `NuvTools.Notification.Mail.Twilio` (Twilio Email API) |
| **Chat** | `NuvTools.Notification.Chat` | `NuvTools.Notification.Chat.WhatsApp.Meta` (WhatsApp through the Meta Cloud API) |
| **Realtime** | `NuvTools.Notification.Realtime` | `NuvTools.Notification.Realtime.Azure.SignalR` (server), `NuvTools.Notification.Realtime.Azure.SignalR.Client` |

### Key Interfaces

- **Messaging sender**: `IMessageSender<TBody>` — `SendAsync(Message<TBody>, CancellationToken)`
- **Messaging consumer**: `IMessageConsumer<TBody>` — `ConsumeAsync(Message<TBody>, IMessageContext, CancellationToken)`
- **Message lifecycle**: `IMessageContext` — `CompleteAsync`, `AbandonAsync`, `DeadLetterAsync` (explicit acknowledgment; `AutoCompleteMessages` defaults to `false`)
- **Mail**: `IMailService` — `SendAsync(MailMessage, CancellationToken)` returning `MailSendResult` (`Reference`, `TrackingLocation`)
- **Chat**: `IChatService` — `Channel`, `SendAsync(ChatMessage, CancellationToken)`, `MarkAsReadAsync`, `DownloadFileAsync`; `IChatWebhookService` — `ReceiveAsync(ChatWebhookRequest, CancellationToken)`
- **Realtime sender**: `Realtime.Interfaces.IMessageSender<T>` — `SendAsync(T, CancellationToken)` (separate namespace from messaging sender)
- **Realtime user sender**: `Realtime.Interfaces.IUserMessageSender<T>` — `SendAsync(string userId, T, CancellationToken)`, to the connections of one user only

### Message Envelope Pattern

`Message<T>` wraps payloads with metadata: `MessageId` (auto GUID), `CorrelationId`, `Subject`, `SessionId` (for ordered processing), `TimeToLive`, `ScheduledEnqueueTime` (delayed delivery), and `Properties` dictionary for custom headers.

### Azure Service Bus Receiver Hierarchy

```
BackgroundService
  └─ AzureServiceBusReceiverBase<TBody, TConsumer>    (shared processing, error handling, retry)
       ├─ AzureServiceBusReceiver<TBody, TConsumer>    (standard parallel processing)
       └─ AzureServiceBusSessionReceiver<TBody, TConsumer> (sequential per-SessionId, MaxConcurrentCallsPerSession=1)
```

- **Consumer resolution**: Creates a new DI scope per message (`ServiceProvider.CreateScope()`), resolves `TConsumer` from that scope.
- **Error handling**: Deserialization failures → dead-letter. Consumer exceptions → abandon for retry. Message lock lost → warning logged, Azure retries. Processor stopped → restart with 3 exponential backoff attempts (5s, 10s, 20s).
- **Double-completion guard**: Internal `AzureMessageContext` tracks `IsMessageCompleted` flag to prevent calling complete/abandon/dead-letter twice.

### Azure Service Bus Sender

`AzureServiceBusSender<TBody>` is abstract — subclass to specify entity. Supports initialization from `ServiceBusClient`, connection string, or `MessagingSection`.

### Service Bus Authentication

`ServiceBusClientFactory.Create(MessagingSection, TokenCredential?)` is the single place a `ServiceBusClient` is built. `ConnectionString` (shared access key) takes precedence; otherwise `FullyQualifiedNamespace` is used with the supplied credential, or a `DefaultAzureCredential` derived from `ManagedIdentityClientId`. Senders and both receivers take an optional trailing `TokenCredential`.

`DefaultAzureCredential` comes from **Azure.Core 1.60+**, which absorbed the Azure.Identity types — referencing `Azure.Identity` as well makes them ambiguous (CS0433), so this package references `Azure.Core` directly instead.

Receivers build their processor from the base class's `Client` rather than opening a second connection, which is why they use explicit constructors instead of primary constructors (derived field initializers run before the base constructor).

### SignalR Convention

`AzureSignalRSender<T>` broadcasts via `hubContext.Clients.All` and `AzureSignalRUserSender<T>` sends via `hubContext.Clients.User(userId)`, both on method name `"Consume_{typeof(T).Name}"` (built in one place, `SignalRMethodName.For<T>()`). The client type must have the same name as the server type.

On the client, `AzureSignalRClient` is one connection for any number of message types (`Subscribe<T>(Action<T>)`), with an optional access token provider (required to receive user-targeted messages), automatic reconnection, a `Reconnected` event and async disposal; it delivers every message. `AzureSignalRReceiver<T>` opens one connection per type and applies debouncing (default 1000ms), raising only the last message of each window — keep it for "something changed" notices, never for messages that must all arrive.

### Mail Layering Rule

The application layer references **only** `NuvTools.Notification.Mail`. Implementation packages must not declare abstractions of their own — no provider-specific interface, message or result type. Every provider-neutral capability (`TextBody`, `Headers`, `Tags`, `ScheduledFor`, `MailAddress.Variables`, `MailPart.ContentId`, `MailSendResult`) lives in the abstraction; implementation packages hold only the service, its configuration section and internal DTOs.

Capabilities a provider cannot honor throw `NotSupportedException` (e.g., SMTP for `ScheduledFor`, `Tags` and `Variables`) — never silently ignored, since sending immediately or with unresolved placeholders is worse than failing.

### Twilio Email Convention

`TwilioMailService` is a typed `HttpClient` posting to `POST {BaseUrl}v1/Emails` (`https://comms.twilio.com/` by default) with Basic authentication built from `AccountSid:AuthToken`. This is the **Twilio Email API**, not the legacy SendGrid v3 API.

- **Registration**: `AddTwilioMail(configuration)` is the only entry point — it binds the section, configures the client, applies `AddStandardResilienceHandler`, and registers the service as `IMailService`.
- **Async by design**: the API answers `202 Accepted` with `{ operationId, operationLocation }`, mapped to `MailSendResult.Reference`/`TrackingLocation`. Acceptance is not delivery.
- **Error handling**: non-2xx responses throw `TwilioMailException` carrying the status code and raw body (Twilio returns all validation errors at once). Matches the "exceptions propagate" style of `SMTPMailService`.
- **Attachments**: streams are Base64-encoded in memory; `contentType` is `"{MediaType}/{MediaExtension}"` and `filename` comes from the required `MailPart.FileName`. Requests over 10 MB are rejected locally.
- **Twilio-only settings** (e.g., `IpPoolName`) live in `TwilioMailConfigurationSection`, never on the message.

### Chat Convention

`NuvTools.Notification.Chat` knows no channel: no name, limit or rule of WhatsApp, Telegram or any other belongs there. A new channel is a new package, `NuvTools.Notification.Chat.<Channel>`, with the provider last when the channel has several (`Chat.WhatsApp.Meta`), and it changes nothing in the others.

- **Sending and receiving** go only through the abstraction. What a channel lacks throws `NotSupportedException`, as in Mail.
- **Administration that exists at one provider only** (Meta's template approval and account sign-up) stays in its package, with public contracts prefixed by the provider (`IMetaWhatsAppTemplateService`). This is the one exception to the Mail layering rule: putting them in the abstraction would couple every channel to WhatsApp.
- **Extra webhook data** goes in a type derived from `ChatNotification` (`MetaWhatsAppNotification`); extra error data, in one derived from `ChatException`.
- **Several channels** are several registrations of the same interfaces, picked by `Channel`.

### WhatsApp (Meta) Convention

`MetaGraphClient` is the single place that calls the Graph API (credentials, errors, parsing).

- **Multi-tenant by call**: `ChatSender` / `MetaWhatsAppAccount` carry the customer's ID and token; the configuration holds only defaults. Both records leave the token out of `ToString()`.
- **Retries**: only 429 and connections never made. The API has no idempotency key, so a timeout or 5xx is never repeated. A 429 does not open the circuit breaker, which is shared by all senders.
- **Logging**: `RemoveAllLoggers()` on the client, because the code exchange carries the app secret in the query string.
- **Files**: `SendAsync` builds the payload before uploading, so a message that would be refused uploads nothing.
- **Webhooks**: the signature is over the raw bytes. Unknown kinds and fields are left out, never an error.

### Serialization

All message serialization uses `System.Text.Json` with `JsonSerializerDefaults.Web` (camelCase property names). The Twilio DTOs additionally pin every property with explicit `[JsonPropertyName]` because the API mixes casings (`filename` vs `contentType`).

## Configuration Pattern

All libraries use `IOptions<TSection>` with typed configuration classes registered via `ServiceCollectionExtensions`:
- `AddMessagingQueueConfiguration<T>(services, configuration, sectionName)` → `MessagingSection`
- `AddMailConfiguration<T>(services, configuration, sectionName)` → `MailConfigurationSection` or a derived provider section
- `AddSmtpMail(services, configuration, sectionName)` → `SmtpMailConfigurationSection` + `IMailService`
- `AddChatConfiguration<T>(services, configuration, sectionName)` → `ChatConfigurationSection` or a derived provider section
- `AddMetaWhatsApp(services, configuration, sectionName, configureResilience)` → `MetaWhatsAppConfigurationSection` + the two chat services and the two Meta administration services
- `AddTwilioMail(services, configuration, sectionName, configureResilience)` → `TwilioMailConfigurationSection` + typed `HttpClient` as `IMailService`

Mail configuration classes form a hierarchy: `MailConfigurationSection` (abstraction) holds only what every provider shares (`From`, `DisplayName`); `SmtpMailConfigurationSection` and `TwilioMailConfigurationSection` live in their own packages and add the infrastructure settings.

Default config section names must contain **no dots** and no `NuvTools` prefix — a dotted key cannot be overridden by an environment variable on Linux/Azure App Service (`MailTwilio__AuthToken` works, `NuvTools.Notification.Mail.Twilio__AuthToken` does not). Current names: `"Mail"`, `"MailSmtp"`, `"MailTwilio"`, `"Chat"`, `"ChatWhatsAppMeta"`, `"Messaging"`. Realtime has no configuration section.

## Project Settings

- **Target Frameworks**: `net8.0;net9.0;net10.0;net11.0` (building requires the .NET 11 SDK)
- **Dependency policy**: each target framework references `Microsoft.Extensions.*` / `Microsoft.AspNetCore.*` / `System.Security.Cryptography.Pkcs` from its own .NET line (`net8.0` → 8.0.x, `net9.0` → 9.0.x, `net10.0` → 10.0.x, `net11.0` → 11.0.x). Exception: the Azure SDK packages (`Messaging.Azure.ServiceBus`, `Realtime.Azure.SignalR`) keep `Microsoft.Extensions.*` on 10.0.x below `net11.0`, because Azure.Core 1.64+ requires Microsoft.Extensions >= 10.0.10 on every framework.
- **Assembly Signing**: All projects use `.snk` strong name signing
- **Nullable Reference Types**: Enabled
- **Implicit Usings**: Enabled
- **XML Documentation**: Generated for all public APIs
- **Code Analysis**: `EnforceCodeStyleInBuild` enabled

## CI and Releasing

`.github/workflows/ci.yml` builds the solution in Release with `-warnaserror` and runs the tests on every push and pull request to `main`.

Each package has its own manually-run publish workflow (`mail-publish.yml`, `smtp-publish.yml`, `twilio-publish.yml`, `chat-publish.yml`, `chat-whatsapp-meta-publish.yml`, `messaging-publish.yml`, `servicebus-publish.yml`, `realtime-publish.yml`, `signalr-publish.yml` and `signalr-client-publish.yml`), calling the reusable `package-publish.yml`. It reads `<Version>` from the `.csproj` (never computes it), verifies the package, pushes through nuget.org trusted publishing behind the `nuget` environment, and then writes the release tag (`mail-vX.Y.Z`, `smtp-vX.Y.Z`, `twilio-vX.Y.Z`, `chat-vX.Y.Z`, `chat-whatsapp-meta-vX.Y.Z`, `messaging-vX.Y.Z`, `servicebus-vX.Y.Z`, `realtime-vX.Y.Z`, `signalr-vX.Y.Z` and `signalr-client-vX.Y.Z`). See *Releasing* in the README.

- A new package needs its own small workflow file and a row in the README table.
- The SourceLink and symbol settings (`PublishRepositoryUrl`, `EmbedUntrackedSources`, `IncludeSymbols`, `snupkg`) must be in every packable project: the workflow fails a package without its `.snupkg`.
- A package referenced as a project by another of this repository is published first; see *Releasing* in the README for the order.
