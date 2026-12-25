namespace NuvTools.Notification.Chat;

/// <summary>
/// An HTTP request a provider made to the application.
/// </summary>
/// <param name="Method">The HTTP method.</param>
/// <param name="Body">
/// The body, byte by byte as received. Providers sign those bytes, so a body serialized again does not match.
/// </param>
public record ChatWebhookRequest(string Method, ReadOnlyMemory<byte> Body)
{
    /// <summary>Gets the headers.</summary>
    public IReadOnlyDictionary<string, string> Headers { get; init; } = new Dictionary<string, string>();

    /// <summary>Gets the values of the query string, already decoded.</summary>
    public IReadOnlyDictionary<string, string> Query { get; init; } = new Dictionary<string, string>();

    /// <summary>
    /// Finds a header, ignoring the case of its name.
    /// </summary>
    /// <param name="name">The name of the header.</param>
    /// <returns>The value, or <c>null</c> when the request does not have it.</returns>
    public string? Header(string name) =>
        Headers.FirstOrDefault(header => string.Equals(header.Key, name, StringComparison.OrdinalIgnoreCase)).Value;
}
