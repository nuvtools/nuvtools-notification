namespace NuvTools.Notification.Sms.Twilio;

/// <summary>
/// Represents errors that occur during Twilio SMS operations.
/// </summary>
public class TwilioSmsException : Exception
{
    /// <summary>
    /// Initializes a new instance of the <see cref="TwilioSmsException"/> class.
    /// </summary>
    public TwilioSmsException()
    {
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="TwilioSmsException"/> class with a specified error message.
    /// </summary>
    /// <param name="message">The message that describes the error.</param>
    public TwilioSmsException(string message) : base(message)
    {
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="TwilioSmsException"/> class with a specified error message
    /// and a reference to the inner exception that is the cause of this exception.
    /// </summary>
    /// <param name="message">The message that describes the error.</param>
    /// <param name="innerException">The exception that is the cause of the current exception.</param>
    public TwilioSmsException(string message, Exception innerException) : base(message, innerException)
    {
    }
}
