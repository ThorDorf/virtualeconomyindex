using VirtualEconomyIndex.Domain.Accounts;
using VirtualEconomyIndex.Notifications.Delivery;

namespace VirtualEconomyIndex.Notifications.Channels.Email;

/// <summary>The <c>Email</c> channel: hands every message to the transport that <c>Email:Provider</c> selects.</summary>
public sealed class EmailNotificationSender(IEmailTransport transport) : INotificationSender
{
    public NotificationChannelType ChannelType => NotificationChannelType.Email;

    public Task<NotificationSendResult> SendAsync(NotificationMessage message, CancellationToken cancellationToken) =>
        transport.SendAsync(message, cancellationToken);
}
