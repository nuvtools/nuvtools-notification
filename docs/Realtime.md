# Realtime

Real-time notification libraries using Azure SignalR for live broadcasting and receiving.

## Libraries

| Library | Type | Description |
|---------|------|-------------|
| **NuvTools.Notification.Realtime** | Abstraction | `IMessageSender<T>` for broadcasting messages and `IUserMessageSender<T>` for sending them to a single user. |
| **NuvTools.Notification.Realtime.Azure.SignalR** | Implementation | Server-side SignalR implementation. `AzureSignalRSender<T>` broadcasts to all connected clients and `AzureSignalRUserSender<T>` sends to the connections of one user, both on the method name `"Consume_{TypeName}"`. |
| **NuvTools.Notification.Realtime.Azure.SignalR.Client** | Implementation | Client-side `AzureSignalRClient` (one connection, many message types, access token, every message delivered) and `AzureSignalRReceiver<T>` (one connection per type, with debouncing). |

## Installation

```bash
dotnet add package NuvTools.Notification.Realtime
dotnet add package NuvTools.Notification.Realtime.Azure.SignalR
dotnet add package NuvTools.Notification.Realtime.Azure.SignalR.Client
```

## Quick Start

### Server-side Sending

```csharp
// To every connected client
await orderSender.SendAsync(new OrderReceived { OrderId = orderId }, cancellationToken);

// Only to the connections of one user (the answer of a request, or data other users must not see)
await reportSender.SendAsync(userId.ToString(), new ReportReady { ReportId = reportId }, cancellationToken);
```

### Client-side Receiving

`AzureSignalRClient` keeps one connection for every message type the application listens to:

```csharp
await using var client = new AzureSignalRClient(
    "https://yourapp.com/hub-endpoint",
    accessTokenProvider: () => GetAccessTokenAsync());

client.Subscribe<OrderReceived>(message => Console.WriteLine($"Order {message.OrderId}"));
client.Subscribe<ReportReady>(message => Console.WriteLine($"Report {message.ReportId}"));

// Messages sent while the connection was down are lost: refresh what mirrors server state.
client.Reconnected += () => RefreshDashboard();

await client.StartAsync();
```

`AzureSignalRReceiver<T>` opens one connection for a single message type and, within each debounce window
(default 1000ms), raises only the last message — suited to "something changed, refresh" notices:

```csharp
var receiver = new AzureSignalRReceiver<OrderReceived>("https://yourapp.com/hub-endpoint");
receiver.MessageReceived += (message, token) => Console.WriteLine($"Order {message.OrderId}");
await receiver.ConnectAsync();
```

## Architecture

### SignalR Method Convention

Both server senders send on the method name `"Consume_{typeof(T).Name}"`, and both client types listen on the same
name. The client message type must therefore have **the same name** as the server type; its properties are bound
from the JSON payload (camelCase on the wire, matched case-insensitively).

### Sending to a User

`AzureSignalRUserSender<T>` uses `Clients.User(userId)`, which SignalR resolves through `IUserIdProvider` — by default
the `NameIdentifier` claim. The connection must therefore be authenticated (pass `accessTokenProvider` to
`AzureSignalRClient`), and with Azure SignalR Service the claim must be kept in the service access token (when
`ClaimsProvider` filters claims, do not filter it out).

### Dependency Injection Setup

```csharp
// Configure SignalR
services.AddSignalR();

// One registration per message type...
services.AddSingleton<IMessageSender<OrderReceived>, AzureSignalRSender<OrderReceived>>();

// ...or open generics for every type
services.AddSingleton(typeof(IMessageSender<>), typeof(AzureSignalRSender<>));
services.AddSingleton(typeof(IUserMessageSender<>), typeof(AzureSignalRUserSender<>));

// Map hub endpoint
app.MapHub<SignalRHub>("/hub-endpoint");
```
