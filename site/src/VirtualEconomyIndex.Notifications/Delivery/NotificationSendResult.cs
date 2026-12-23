namespace VirtualEconomyIndex.Notifications.Delivery;

/// <summary>What became of one send. <paramref name="Error"/> never holds an address, a token or a key.</summary>
public sealed record NotificationSendResult(NotificationSendStatus Status, string? Error = null)
{
    public static NotificationSendResult Sent { get; } = new(NotificationSendStatus.Sent);
}
