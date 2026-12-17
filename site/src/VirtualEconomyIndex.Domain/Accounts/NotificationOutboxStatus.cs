namespace VirtualEconomyIndex.Domain.Accounts;

/// <summary>Values of the <c>NotificationOutboxStatus</c> column, stored by name (data model section 0).</summary>
public enum NotificationOutboxStatus
{
    Pending,
    Sending,
    Sent,
    Failed,
    Cancelled,
}
