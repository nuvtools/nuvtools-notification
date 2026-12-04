using Microsoft.AspNetCore.SignalR.Client;

namespace NuvTools.Notification.Realtime.Azure.SignalR.Client;

/// <summary>
/// A single SignalR connection to a hub that receives any number of message types, each through its own subscription.
/// </summary>
/// <remarks>
/// <para>
/// Each message type is received on the method name "Consume_{TypeName}", the same one the server senders
/// (<c>AzureSignalRSender&lt;T&gt;</c> and <c>AzureSignalRUserSender&lt;T&gt;</c>) send on: the client type must have
/// the same name as the server type, and its properties are bound from the JSON payload.
/// </para>
/// <para>
/// Unlike <see cref="AzureSignalRReceiver{T}"/>, which opens one connection per message type and keeps only the last
/// message of each debounce window, this client shares one connection and delivers every message. When the hub
/// requires an authenticated user (e.g., messages sent to a single user), pass an access token provider.
/// </para>
/// <para>
/// The connection reconnects automatically after a drop. Messages sent while it was down are lost: subscribe to
/// <see cref="Reconnected"/> to refresh whatever mirrors server state.
/// </para>
/// </remarks>
public sealed class AzureSignalRClient : IAsyncDisposable
{
    private readonly HubConnection _connection;

    /// <summary>
    /// Creates the client. The connection is only opened by <see cref="StartAsync"/>.
    /// </summary>
    /// <param name="url">The URL of the SignalR hub to connect to.</param>
    /// <param name="accessTokenProvider">
    /// Optional provider of the access token sent when connecting, for hubs that authenticate the user.
    /// It is called on every (re)connection, so it can return a refreshed token.
    /// </param>
    public AzureSignalRClient(string url, Func<Task<string?>>? accessTokenProvider = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(url);

        _connection = new HubConnectionBuilder()
            .WithUrl(url, options =>
            {
                if (accessTokenProvider is not null)
                    options.AccessTokenProvider = accessTokenProvider;
            })
            .WithAutomaticReconnect()
            .Build();

        _connection.Reconnected += _ =>
        {
            Reconnected?.Invoke();
            return Task.CompletedTask;
        };
    }

    /// <summary>
    /// Raised when the connection comes back after a drop. Messages sent while it was down were not received.
    /// </summary>
    public event Action? Reconnected;

    /// <summary>
    /// The current state of the connection.
    /// </summary>
    public HubConnectionState State => _connection.State;

    /// <summary>
    /// Registers a handler for messages of type <typeparamref name="T"/>, received on the method name "Consume_{TypeName}".
    /// </summary>
    /// <typeparam name="T">The type of message to receive. Its name must match the type name the server sends.</typeparam>
    /// <param name="handler">The handler invoked for every message received.</param>
    /// <returns>A subscription that removes the handler when disposed.</returns>
    /// <remarks>Can be called before or after <see cref="StartAsync"/>.</remarks>
    public IDisposable Subscribe<T>(Action<T> handler)
    {
        ArgumentNullException.ThrowIfNull(handler);

        return _connection.On($"Consume_{typeof(T).Name}", handler);
    }

    /// <summary>
    /// Opens the connection. Does nothing when it is not disconnected (already connecting, connected or reconnecting).
    /// </summary>
    /// <param name="cancellationToken">A token to observe while waiting for the connection to start.</param>
    /// <returns>A task representing the asynchronous start operation.</returns>
    /// <remarks>A failure to connect propagates; the caller decides whether realtime is optional.</remarks>
    public async Task StartAsync(CancellationToken cancellationToken = default)
    {
        if (_connection.State != HubConnectionState.Disconnected)
            return;

        await _connection.StartAsync(cancellationToken).ConfigureAwait(false);
    }

    /// <summary>
    /// Closes the connection and releases it.
    /// </summary>
    /// <returns>A task representing the asynchronous dispose operation.</returns>
    public ValueTask DisposeAsync() => _connection.DisposeAsync();
}
