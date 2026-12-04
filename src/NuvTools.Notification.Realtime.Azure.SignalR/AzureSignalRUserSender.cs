using Microsoft.AspNetCore.SignalR;
using NuvTools.Notification.Realtime.Interfaces;

namespace NuvTools.Notification.Realtime.Azure.SignalR;

/// <summary>
/// Azure SignalR implementation of <see cref="IUserMessageSender{T}"/> for sending real-time messages to the
/// connections of a single user.
/// </summary>
/// <typeparam name="T">The type of message to send. Must be a reference type.</typeparam>
/// <param name="hubContext">The SignalR hub context used to send messages to clients.</param>
/// <remarks>
/// Uses the same method name as <see cref="AzureSignalRSender{T}"/> ("Consume_{TypeName}"), so a client receives the
/// message with the same handler whether it was broadcast or sent to its user. The user is resolved by SignalR's
/// <see cref="IUserIdProvider"/> (by default the <c>NameIdentifier</c> claim): the connection must be authenticated
/// and, with Azure SignalR Service, that claim must be kept in the service access token.
/// </remarks>
public class AzureSignalRUserSender<T>(IHubContext<SignalRHub> hubContext) : IUserMessageSender<T> where T : class
{
    /// <summary>
    /// Sends a message asynchronously to every connection of the given user.
    /// </summary>
    /// <param name="userId">The user identifier, as <see cref="IUserIdProvider"/> resolves it.</param>
    /// <param name="message">The message to send.</param>
    /// <param name="cancellationToken">A token to observe while waiting for the operation to complete.</param>
    /// <returns>A task representing the asynchronous send operation.</returns>
    public async Task SendAsync(string userId, T message, CancellationToken cancellationToken)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(userId);

        await hubContext.Clients.User(userId).SendAsync(SignalRMethodName.For<T>(), message, cancellationToken);
    }
}
