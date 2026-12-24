using VirtualEconomyIndex.Domain.Accounts;

namespace VirtualEconomyIndex.Notifications.Delivery;

/// <summary>Sends rendered notifications over one channel (architecture section 7).</summary>
public interface INotificationSender
{
    NotificationChannelType ChannelType { get; }

    Task<NotificationSendResult> SendAsync(NotificationMessage message, CancellationToken cancellationToken);
}
