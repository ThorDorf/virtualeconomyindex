using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Data.Composition.Jobs;

namespace VirtualEconomyIndex.Data.Composition.MemoryLimit;

/// <summary>
/// Keeps the program small on a host that gives 1 GB to everything together. .NET sees the memory of the whole server and
/// lets its own grow, and its hard limit does not work in a 32-bit program. The cached query answers have no size, so
/// nothing else limits them. Asked after every new cached answer and after every job step; it has no timer of its own.
/// </summary>
public sealed partial class MemoryLimiter(
    IManagedHeap heap,
    IMemoryCache memoryCache,
    IOptions<MemoryLimitOptions> options,
    TimeProvider timeProvider,
    ILogger<MemoryLimiter> logger) : IJobStepCompletedHandler
{
    private const long BytesPerMegabyte = 1024 * 1024;

    private readonly Lock clearing = new();

    private long? lastClearedAt;

    public Task OnStepCompletedAsync(JobStepCompletion completion, CancellationToken cancellationToken)
    {
        ClearUpWhenNeeded();
        return Task.CompletedTask;
    }

    public void ClearUpWhenNeeded()
    {
        var limits = options.Value;
        var before = heap.UsedBytes;
        if (before <= limits.CollectAboveMegabytes * BytesPerMegabyte || !clearing.TryEnter())
        {
            return;
        }

        try
        {
            if (lastClearedAt is { } last && timeProvider.GetElapsedTime(last) < TimeSpan.FromSeconds(limits.MinimumSecondsBetween))
            {
                return;
            }

            heap.Collect();
            var dropsAnswers = heap.UsedBytes > limits.KeepAtMostMegabytes * BytesPerMegabyte && memoryCache is MemoryCache;
            if (dropsAnswers)
            {
                ((MemoryCache)memoryCache).Compact(limits.DroppedAnswersPercent / 100.0);
                heap.Collect();
            }

            lastClearedAt = timeProvider.GetTimestamp();
            LogClearedUp(logger, before / BytesPerMegabyte, heap.UsedBytes / BytesPerMegabyte, dropsAnswers);
        }
        finally
        {
            clearing.Exit();
        }
    }

    [LoggerMessage(Level = LogLevel.Information, Message = "Memory cleared up from {BeforeMegabytes} to {AfterMegabytes} megabytes, cached answers dropped: {DropsAnswers}")]
    private static partial void LogClearedUp(ILogger logger, long beforeMegabytes, long afterMegabytes, bool dropsAnswers);
}
