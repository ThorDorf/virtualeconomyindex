namespace VirtualEconomyIndex.Worker.Jobs.Notifications.NotificationDispatchJob;

/// <summary>Sends queued notifications. The job calls it for everything that is due; the sign-in page for its one message.</summary>
public interface INotificationDispatcher
{
    /// <summary>Sends due messages in batches until none is left or <paramref name="deadlineUtc"/> is near.</summary>
    Task<NotificationDispatchSummary> DispatchDueAsync(DateTime deadlineUtc, CancellationToken cancellationToken);

    /// <summary>
    /// Sends the one message with this key now, so that a visitor who waits for a sign-in link does not wait for the next scheduled
    /// call. When it fails, the message stays in the queue and the job sends it.
    /// </summary>
    Task<NotificationDispatchSummary> DispatchOneAsync(string deduplicationKey, CancellationToken cancellationToken);
}
