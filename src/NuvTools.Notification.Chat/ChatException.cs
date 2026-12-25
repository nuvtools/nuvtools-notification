namespace NuvTools.Notification.Chat;

/// <summary>
/// Represents a failure reported by a chat provider. Each provider derives its own exception from this one.
/// </summary>
public class ChatException : Exception
{
    /// <summary>
    /// Initializes a new instance of the <see cref="ChatException"/> class with a custom message.
    /// </summary>
    /// <param name="message">The message that describes the error.</param>
    public ChatException(string message) : base(message) { }

    /// <summary>
    /// Initializes a new instance of the <see cref="ChatException"/> class with a custom message and inner exception.
    /// </summary>
    /// <param name="message">The message that describes the error.</param>
    /// <param name="innerException">The exception that caused the current exception.</param>
    public ChatException(string message, Exception? innerException) : base(message, innerException) { }

    /// <summary>Gets the provider's error code, when available.</summary>
    public string? ErrorCode { get; init; }

    /// <summary>
    /// Gets whether the request was refused by a limit that passes with time, so sending it again later is
    /// safe and may work.
    /// </summary>
    public bool IsTransient { get; init; }
}
