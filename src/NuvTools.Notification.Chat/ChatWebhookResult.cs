namespace NuvTools.Notification.Chat;

/// <summary>
/// What a request of the provider turned out to be.
/// </summary>
public record ChatWebhookResult
{
    /// <summary>A request that did not come from the provider. Answer it with status 403.</summary>
    public static readonly ChatWebhookResult Refused = new();

    /// <summary>Gets whether the request is genuine. Answer it with status 200, or 403 when it is not.</summary>
    public bool IsAccepted { get; init; }

    /// <summary>Gets the body the provider expects in the answer, when it expects one.</summary>
    public string? Answer { get; init; }

    /// <summary>Gets the MIME type of <see cref="Answer"/>.</summary>
    public string AnswerContentType { get; init; } = "text/plain";

    /// <summary>
    /// Gets what the request carries. A provider may return a type derived from <see cref="ChatNotification"/>,
    /// with what exists only in its channel.
    /// </summary>
    public ChatNotification Notification { get; init; } = new();
}
