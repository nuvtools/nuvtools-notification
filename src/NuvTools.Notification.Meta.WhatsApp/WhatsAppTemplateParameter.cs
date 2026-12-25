namespace NuvTools.Notification.Meta.WhatsApp;


/// <summary>
/// The value of a template variable, or its sample when the template is created.
/// </summary>
/// <param name="Value">The value.</param>
/// <param name="Name">The name of the variable, for a template with named variables; <c>null</c> for numbered ones.</param>
public record WhatsAppTemplateParameter(string Value, string? Name = null);
