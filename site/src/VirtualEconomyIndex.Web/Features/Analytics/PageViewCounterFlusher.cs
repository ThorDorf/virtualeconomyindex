using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Data.Writers;

namespace VirtualEconomyIndex.Web.Features.Analytics;

/// <summary>
/// Adds the counts to <c>visit_counters</c>, every page view under <see cref="SourceKey"/>. There is no timer and no
/// background service (shared IIS hosting keeps no process running, TECH-4): the first counted request after the flush
/// interval starts one flush that the request does not await, and the application stopping starts a last one.
/// </summary>
public sealed partial class PageViewCounterFlusher
{
    public const string SourceKey = "AllPageViews";

    private readonly PageViewCounterStore store;
    private readonly IServiceScopeFactory scopeFactory;
    private readonly IOptions<PageViewCounterOptions> options;
    private readonly TimeProvider timeProvider;
    private readonly ILogger<PageViewCounterFlusher> logger;
    private long lastFlushTimestamp;
    private int flushRunning;

    public PageViewCounterFlusher(
        PageViewCounterStore store,
        IServiceScopeFactory scopeFactory,
        IOptions<PageViewCounterOptions> options,
        TimeProvider timeProvider,
        IHostApplicationLifetime lifetime,
        ILogger<PageViewCounterFlusher> logger)
    {
        ArgumentNullException.ThrowIfNull(lifetime);

        this.store = store;
        this.scopeFactory = scopeFactory;
        this.options = options;
        this.timeProvider = timeProvider;
        this.logger = logger;
        lastFlushTimestamp = timeProvider.GetTimestamp();
        lifetime.ApplicationStopping.Register(FlushForStopping);
    }

    /// <summary>
    /// Called after a request was counted. Starts one flush, not awaited, when the interval has passed since the last
    /// flush and no flush is running.
    /// </summary>
    public void NotifyViewCounted()
    {
        var interval = TimeSpan.FromSeconds(options.Value.FlushIntervalSeconds);
        if (timeProvider.GetElapsedTime(Interlocked.Read(ref lastFlushTimestamp)) < interval)
        {
            return;
        }

        _ = Task.Run(() => FlushAsync(CancellationToken.None));
    }

    /// <summary>
    /// Takes the totals and adds them through <see cref="IVisitCounterWriter"/>. Returns false when another flush was
    /// running or a write failed (the counts not written are kept for the next flush).
    /// </summary>
    public async Task<bool> FlushAsync(CancellationToken cancellationToken)
    {
        if (Interlocked.CompareExchange(ref flushRunning, 1, 0) != 0)
        {
            return false;
        }

        try
        {
            Interlocked.Exchange(ref lastFlushTimestamp, timeProvider.GetTimestamp());
            var taken = store.Take();
            if (taken.Count == 0)
            {
                return true;
            }

            var written = 0;
            try
            {
                using var scope = scopeFactory.CreateScope();
                var writer = scope.ServiceProvider.GetRequiredService<IVisitCounterWriter>();
                foreach (var (day, sourceKey, count) in taken)
                {
                    await writer.AddAsync(day, sourceKey, count, cancellationToken);
                    written++;
                }

                return true;
            }
            catch (Exception exception)
            {
                for (var index = written; index < taken.Count; index++)
                {
                    store.Add(taken[index].Day, taken[index].SourceKey, taken[index].Count);
                }

                LogFlushFailed(logger, exception);
                return false;
            }
        }
        finally
        {
            Interlocked.Exchange(ref flushRunning, 0);
        }
    }

    private void FlushForStopping()
    {
        // The stopping callback is synchronous; waiting here lets the last flush finish before the process ends.
        FlushAsync(CancellationToken.None).GetAwaiter().GetResult();
    }

    [LoggerMessage(EventId = 1, Level = LogLevel.Warning, Message = "The page-view counts could not be added to visit_counters; they are kept for the next flush.")]
    private static partial void LogFlushFailed(ILogger logger, Exception exception);
}
