namespace VirtualEconomyIndex.Data.Composition.Hosting;

/// <summary>
/// Counters of the <c>application_log</c> logger provider since the process started, for <c>/owner/status/</c>
/// (architecture section 9.7). All three stay 0 where the provider is not used (Development).
/// </summary>
public interface IApplicationLogStatistics
{
    /// <summary>Entries written to <c>application_log</c>.</summary>
    long WrittenEntryCount { get; }

    /// <summary>Entries dropped because the queue was full (the oldest goes first).</summary>
    long DroppedEntryCount { get; }

    /// <summary>Entries whose write failed, for example while the table does not exist yet.</summary>
    long FailedWriteCount { get; }
}
