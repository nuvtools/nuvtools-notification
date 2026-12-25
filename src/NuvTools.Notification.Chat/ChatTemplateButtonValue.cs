namespace NuvTools.Notification.Chat;

/// <summary>
/// What is sent for a button of a template.
/// </summary>
/// <param name="Index">The position of the button in the template, from 0.</param>
/// <param name="Type">The kind of button.</param>
/// <param name="Value">
/// For a reply, the value received in <see cref="ChatReceivedMessage.ButtonId"/>; for an address, the text
/// that replaces its variable.
/// </param>
public record ChatTemplateButtonValue(int Index, ChatTemplateButtonType Type, string Value);
