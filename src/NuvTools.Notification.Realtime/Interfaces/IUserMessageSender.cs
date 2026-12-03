namespace NuvTools.Notification.Realtime.Interfaces;

/// <summary>
/// Sends real-time messages to the connections of a single user, instead of broadcasting them to every client.
/// </summary>
/// <typeparam name="T">The type of message to send.</typeparam>
/// <remarks>
/// Use it when the message is meant for whoever asked for it (e.g., the answer of a request processed in the
/// background) or carries data other users must not receive. Messages for every client go through
/// <see cref="IMessageSender{T}"/>.
/// </remarks>
public interface IUserMessageSender<T> where T : class
{
    /// <summary>
    /// Sends a message to every connection of the user identified by <paramref name="userId"/>.
    /// </summary>
    /// <param name="userId">
    /// The user identifier, as the real-time provider identifies the connection's user (for SignalR, the
    /// <c>NameIdentifier</c> claim of the authenticated connection by default).
    /// </param>
    /// <param name="message">The message to send.</param>
    /// <param name="cancellationToken">A token to observe while waiting for the operation to complete.</param>
    /// <returns>A task representing the asynchronous send operation.</returns>
    Task SendAsync(string userId, T message, CancellationToken cancellationToken);
}
