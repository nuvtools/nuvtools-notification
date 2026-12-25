namespace NuvTools.Notification.Chat;

/// <summary>
/// The value of a template variable.
/// </summary>
/// <param name="Value">The value.</param>
/// <param name="Name">The name of the variable, for a template with named variables; <c>null</c> for numbered ones.</param>
public record ChatTemplateParameter(string Value, string? Name = null);
