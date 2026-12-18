using Microsoft.AspNetCore.OutputCaching;
using Microsoft.Extensions.Caching.Hybrid;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Data.Composition.Jobs;

namespace VirtualEconomyIndex.Data.Composition.CacheInvalidation;

/// <summary>
/// Evicts cached pages and queries by tag at the end of every job step and every <c>/jobs/run</c> call (architecture
/// section 3.4). It is a step-completed handler, not a hosted service and has no timer (TECH-4): jobs and pages share
/// one process (MIN-2). The last seen event identifier is kept in memory. The first call after a start only reads the
/// newest identifier and evicts nothing, because the caches are empty after a start or a recycle. Every later call reads
/// the newer events page by page, evicts every distinct tag once from <see cref="HybridCache"/> and, when one is
/// registered, from the <see cref="IOutputCacheStore"/>, and then moves the last seen identifier forward.
/// A failure is logged and never thrown; the identifier does not move, so the next call retries.
/// Register from the feature's own module. Never add to a central list.
/// </summary>
public sealed partial class CacheInvalidationListener : IJobStepCompletedHandler, IDisposable
{
    /// <summary>After this many failed calls in a row, the failure is logged once at <c>Error</c> instead of <c>Warning</c>.</summary>
    public const int ErrorAfterConsecutiveFailureCount = 5;

    private readonly IServiceProvider serviceProvider;
    private readonly HybridCache hybridCache;
    private readonly IOptions<CacheInvalidationOptions> options;
    private readonly ILogger<CacheInvalidationListener> logger;
    private readonly SemaphoreSlim gate = new(1, 1);

    private long? lastSeenIdentifier;
    private int consecutiveFailureCount;

    public CacheInvalidationListener(
        IServiceProvider serviceProvider,
        HybridCache hybridCache,
        IOptions<CacheInvalidationOptions> options,
        ILogger<CacheInvalidationListener> logger)
    {
        this.serviceProvider = serviceProvider;
        this.hybridCache = hybridCache;
        this.options = options;
        this.logger = logger;
    }

    /// <summary>The identifier of the last event handled; null until the first successful call after a start.</summary>
    public long? LastSeenIdentifier => lastSeenIdentifier;

    public async Task OnStepCompletedAsync(JobStepCompletion completion, CancellationToken cancellationToken)
    {
        try
        {
            await gate.WaitAsync(cancellationToken).ConfigureAwait(false);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            return;
        }

        try
        {
            await HandleNewEventsAsync(cancellationToken).ConfigureAwait(false);
            consecutiveFailureCount = 0;
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            // The application is stopping; the next call after the start begins at the newest identifier anyway.
        }
#pragma warning disable CA1031 // A failure is logged and never thrown; the next call retries (architecture section 3.4).
        catch (Exception exception)
#pragma warning restore CA1031
        {
            consecutiveFailureCount++;
            if (consecutiveFailureCount == ErrorAfterConsecutiveFailureCount)
            {
                LogFailedRepeatedly(logger, consecutiveFailureCount, lastSeenIdentifier, exception);
            }
            else
            {
                LogFailed(logger, consecutiveFailureCount, lastSeenIdentifier, exception);
            }
        }
        finally
        {
            gate.Release();
        }
    }

    public void Dispose()
    {
        gate.Dispose();
    }

    private async Task HandleNewEventsAsync(CancellationToken cancellationToken)
    {
        await using var scope = serviceProvider.CreateAsyncScope();
        var reader = scope.ServiceProvider.GetRequiredService<ICacheInvalidationEventReader>();

        if (lastSeenIdentifier is null)
        {
            lastSeenIdentifier = await reader.ReadNewestIdentifierAsync(cancellationToken).ConfigureAwait(false);
            LogStarted(logger, lastSeenIdentifier.Value);
            return;
        }

        var pageSize = options.Value.MaximumEventsPerCall;
        var position = lastSeenIdentifier.Value;
        var eventCount = 0;
        var tags = new List<string>();
        var seenTags = new HashSet<string>(StringComparer.Ordinal);
        while (true)
        {
            var page = await reader.ReadAfterAsync(position, pageSize, cancellationToken).ConfigureAwait(false);
            foreach (var invalidation in page)
            {
                if (seenTags.Add(invalidation.Tag))
                {
                    tags.Add(invalidation.Tag);
                }

                position = Math.Max(position, invalidation.Identifier);
            }

            eventCount += page.Count;
            if (page.Count < pageSize)
            {
                break;
            }
        }

        if (eventCount == 0)
        {
            return;
        }

        var outputCacheStore = serviceProvider.GetService<IOutputCacheStore>();
        foreach (var tag in tags)
        {
            await hybridCache.RemoveByTagAsync(tag, cancellationToken).ConfigureAwait(false);
            if (outputCacheStore is not null)
            {
                await outputCacheStore.EvictByTagAsync(tag, cancellationToken).ConfigureAwait(false);
            }
        }

        lastSeenIdentifier = position;
        LogEvicted(logger, eventCount, tags.Count, position);
    }

    [LoggerMessage(Level = LogLevel.Debug, Message = "Cache invalidation starts after event {Identifier}; earlier events are ignored because the caches are empty after a start.")]
    private static partial void LogStarted(ILogger logger, long identifier);

    [LoggerMessage(Level = LogLevel.Information, Message = "Cache invalidation handled {EventCount} events and evicted {TagCount} distinct tags; last seen event is now {Identifier}.")]
    private static partial void LogEvicted(ILogger logger, int eventCount, int tagCount, long identifier);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Cache invalidation failed ({ConsecutiveFailureCount} in a row); the last seen event stays {Identifier} and the next call retries.")]
    private static partial void LogFailed(ILogger logger, int consecutiveFailureCount, long? identifier, Exception exception);

    [LoggerMessage(Level = LogLevel.Error, Message = "Cache invalidation failed {ConsecutiveFailureCount} times in a row; cached pages may be stale. The last seen event stays {Identifier}.")]
    private static partial void LogFailedRepeatedly(ILogger logger, int consecutiveFailureCount, long? identifier, Exception exception);
}
