namespace NuvTools.Notification.Meta.WhatsApp;


/// <summary>
/// The category of a template, which decides its price and rules.
/// </summary>
public enum WhatsAppTemplateCategory
{
    /// <summary>Something the person asked for or agreed to, such as an appointment confirmation.</summary>
    Utility,

    /// <summary>Promotions and anything that is neither of the others.</summary>
    Marketing
}
