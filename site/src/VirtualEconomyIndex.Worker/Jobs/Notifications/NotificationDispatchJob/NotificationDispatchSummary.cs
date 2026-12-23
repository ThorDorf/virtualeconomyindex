namespace VirtualEconomyIndex.Worker.Jobs.Notifications.NotificationDispatchJob;

/// <summary>How many messages were claimed and what became of them.</summary>
public sealed record NotificationDispatchSummary(int Claimed, int Sent, int Failed, int Held)
{
    public static NotificationDispatchSummary Empty { get; } = new(0, 0, 0, 0);

    public NotificationDispatchSummary Add(NotificationDispatchSummary other)
    {
        ArgumentNullException.ThrowIfNull(other);
        return new NotificationDispatchSummary(Claimed + other.Claimed, Sent + other.Sent, Failed + other.Failed, Held + other.Held);
    }
}
