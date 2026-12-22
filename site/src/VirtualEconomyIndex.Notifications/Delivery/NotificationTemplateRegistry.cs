using VirtualEconomyIndex.Domain.Accounts;

namespace VirtualEconomyIndex.Notifications.Delivery;

/// <summary>Finds a template by name and channel. Two templates for the same pair are refused.</summary>
public sealed class NotificationTemplateRegistry
{
    private readonly Dictionary<(string, NotificationChannelType), INotificationTemplate> templates;

    public NotificationTemplateRegistry(IEnumerable<INotificationTemplate> templates)
    {
        ArgumentNullException.ThrowIfNull(templates);
        this.templates = templates.ToDictionary(template => (template.TemplateName, template.ChannelType));
    }

    public INotificationTemplate? Find(string templateName, NotificationChannelType channelType) =>
        templates.GetValueOrDefault((templateName, channelType));
}
