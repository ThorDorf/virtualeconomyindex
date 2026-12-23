using System.Text.Json;
using VirtualEconomyIndex.Domain.Accounts;

namespace VirtualEconomyIndex.Notifications.Delivery;

/// <summary>Turns the stored values of a notification into its text, for one template name and channel.</summary>
public interface INotificationTemplate
{
    string TemplateName { get; }

    NotificationChannelType ChannelType { get; }

    NotificationMessage Render(string recipientAddress, JsonElement payload);
}
