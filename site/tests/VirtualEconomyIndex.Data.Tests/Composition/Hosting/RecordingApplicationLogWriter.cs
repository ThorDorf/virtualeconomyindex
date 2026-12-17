using System.Collections.Concurrent;
using VirtualEconomyIndex.Data.Composition.Hosting;

namespace VirtualEconomyIndex.Data.Tests.Composition.Hosting;

/// <summary>
/// A writer that records entries. It can hold the first write until <see cref="Release"/> is called, wait a while per
/// entry, or fail every write.
/// </summary>
public sealed class RecordingApplicationLogWriter : IApplicationLogWriter
{
    private readonly TaskCompletionSource firstWriteStarted = new(TaskCreationOptions.RunContinuationsAsynchronously);
    private readonly TaskCompletionSource released = new(TaskCreationOptions.RunContinuationsAsynchronously);
    private readonly bool holdFirstWrite;
    private readonly TimeSpan delayPerWrite;
    private readonly bool failEveryWrite;

    public RecordingApplicationLogWriter(bool holdFirstWrite = false, TimeSpan delayPerWrite = default, bool failEveryWrite = false)
    {
        this.holdFirstWrite = holdFirstWrite;
        this.delayPerWrite = delayPerWrite;
        this.failEveryWrite = failEveryWrite;
        if (!holdFirstWrite)
        {
            released.SetResult();
        }
    }

    public ConcurrentQueue<ApplicationLogEntry> Entries { get; } = new();

    public Task FirstWriteStarted => firstWriteStarted.Task;

    public void Release() => released.TrySetResult();

    public async Task WriteAsync(ApplicationLogEntry entry, CancellationToken cancellationToken)
    {
        if (firstWriteStarted.TrySetResult() && holdFirstWrite)
        {
            await released.Task.WaitAsync(cancellationToken);
        }

        if (delayPerWrite > TimeSpan.Zero)
        {
            await Task.Delay(delayPerWrite, cancellationToken);
        }

        if (failEveryWrite)
        {
            throw new InvalidOperationException("Table 'application_log' doesn't exist");
        }

        Entries.Enqueue(entry);
    }
}
