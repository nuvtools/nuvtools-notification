namespace NuvTools.Notification.Chat;

/// <summary>
/// A message built from a template registered with the provider, for a channel where a business can only start
/// a conversation with an approved text.
/// </summary>
/// <param name="Name">The name of the template, or its identifier when the provider uses one.</param>
/// <param name="Language">The language code of the template, such as <c>pt_BR</c>.</param>
public record ChatTemplate(string Name, string Language) : ChatContent
{
    /// <summary>
    /// Gets the values of the variables of the body, in order.
    /// </summary>
    public IReadOnlyList<ChatTemplateParameter>? Body { get; init; }

    /// <summary>
    /// Gets the value of the variable of a text header.
    /// </summary>
    public ChatTemplateParameter? HeaderText { get; init; }

    /// <summary>
    /// Gets the file of a media header.
    /// </summary>
    public ChatMedia? HeaderMedia { get; init; }

    /// <summary>
    /// Gets the values of the buttons that take one.
    /// </summary>
    public IReadOnlyList<ChatTemplateButtonValue>? Buttons { get; init; }
}
