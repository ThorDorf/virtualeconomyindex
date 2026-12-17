namespace VirtualEconomyIndex.Data.Composition.Hosting;

/// <summary>The thread-safe counters behind <see cref="IApplicationLogStatistics"/>; one singleton per process.</summary>
public sealed class ApplicationLogStatistics : IApplicationLogStatistics
{
    private long writtenEntryCount;
    private long droppedEntryCount;
    private long failedWriteCount;

    public long WrittenEntryCount => Interlocked.Read(ref writtenEntryCount);

    public long DroppedEntryCount => Interlocked.Read(ref droppedEntryCount);

    public long FailedWriteCount => Interlocked.Read(ref failedWriteCount);

    internal void RecordWritten() => Interlocked.Increment(ref writtenEntryCount);

    internal void RecordDropped() => Interlocked.Increment(ref droppedEntryCount);

    internal void RecordFailedWrite() => Interlocked.Increment(ref failedWriteCount);
}
