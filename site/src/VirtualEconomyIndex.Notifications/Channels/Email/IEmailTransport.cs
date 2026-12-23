using VirtualEconomyIndex.Notifications.Delivery;

namespace VirtualEconomyIndex.Notifications.Channels.Email;

/// <summary>Hands one email to a provider.</summary>
public interface IEmailTransport
{
    Task<NotificationSendResult> SendAsync(NotificationMessage message, CancellationToken cancellationToken);
}
