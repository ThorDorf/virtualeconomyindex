namespace VirtualEconomyIndex.Data.AccountServices.NotificationOutbox;

/// <summary>Queues a notification in the caller's own transaction (architecture section 7, task ACC-005).</summary>
public interface INotificationOutboxWriter
{
    /// <summary>Adds one row to the scoped context and does not save it: the caller's <c>SaveChangesAsync</c> writes it together with the business change.</summary>
    void Add(NotificationOutboxRequest request);

    /// <summary>True when a notification with this key was already queued.</summary>
    Task<bool> ExistsAsync(string deduplicationKey, CancellationToken cancellationToken);
}
