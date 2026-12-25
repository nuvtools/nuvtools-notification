namespace NuvTools.Notification.Chat;

/// <summary>
/// A button the person taps to answer.
/// </summary>
/// <param name="Id">The value received in <see cref="ChatReceivedMessage.ButtonId"/> when it is tapped.</param>
/// <param name="Title">The label.</param>
public record ChatButton(string Id, string Title);
