namespace NuvTools.Notification.Chat;

/// <summary>
/// An error reported by the provider in a notification.
/// </summary>
/// <param name="Code">The provider's code.</param>
/// <param name="Title">The short description.</param>
/// <param name="Details">The explanation, when there is one.</param>
public record ChatError(string? Code, string? Title, string? Details);
