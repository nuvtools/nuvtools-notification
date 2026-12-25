using System.Net;

namespace NuvTools.Notification.Meta.WhatsApp.CloudApi;

/// <summary>
/// Represents an error returned by the Meta WhatsApp API.
/// </summary>
public class MetaWhatsAppException : Exception
{
    // Limits that pass with time: app and account calls, throughput, and messages to the same person.
    private static readonly int[] TransientCodes = [4, 80007, 130429, 131056];

    /// <summary>
    /// Initializes a new instance of the <see cref="MetaWhatsAppException"/> class.
    /// </summary>
    /// <param name="statusCode">The HTTP status code returned by the API.</param>
    /// <param name="errorCode">Meta's error code, when the response has one.</param>
    /// <param name="details">Meta's explanation, when the response has one.</param>
    /// <param name="traceId">The identifier Meta's support asks for.</param>
    /// <param name="responseContent">The raw response body returned by the API.</param>
    public MetaWhatsAppException(HttpStatusCode statusCode, int? errorCode, string? details, string? traceId, string? responseContent)
        : base($"Meta WhatsApp API request failed with status {(int)statusCode} ({statusCode}), code {errorCode?.ToString() ?? "none"}: {details ?? "no details"}")
    {
        StatusCode = statusCode;
        ErrorCode = errorCode;
        TraceId = traceId;
        ResponseContent = responseContent;
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="MetaWhatsAppException"/> class with a custom message.
    /// </summary>
    /// <param name="message">The message that describes the error.</param>
    public MetaWhatsAppException(string message) : base(message) { }

    /// <summary>
    /// Initializes a new instance of the <see cref="MetaWhatsAppException"/> class with a custom message and inner exception.
    /// </summary>
    /// <param name="message">The message that describes the error.</param>
    /// <param name="innerException">The exception that caused the current exception.</param>
    public MetaWhatsAppException(string message, Exception innerException) : base(message, innerException) { }

    /// <summary>Gets the HTTP status code returned by the API, when available.</summary>
    public HttpStatusCode? StatusCode { get; }

    /// <summary>
    /// Gets Meta's error code, when available: for example 190 for an expired token, 131047 when the
    /// 24-hour window is closed and 132001 for a template that does not exist or is not approved.
    /// </summary>
    public int? ErrorCode { get; }

    /// <summary>Gets the identifier Meta's support asks for, when available.</summary>
    public string? TraceId { get; }

    /// <summary>Gets the raw response body returned by the API, when available.</summary>
    public string? ResponseContent { get; }

    /// <summary>
    /// Gets whether the request was refused by a limit that passes with time, so sending it again later is
    /// safe and may work.
    /// </summary>
    public bool IsTransient =>
        StatusCode == HttpStatusCode.TooManyRequests || (ErrorCode is int code && TransientCodes.Contains(code));
}
