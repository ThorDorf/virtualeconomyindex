using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.Net;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Data.Writers;

namespace VirtualEconomyIndex.Web.Seo.CrawlerHits;

/// <summary>
/// Turns the queued crawler requests into rows of <c>crawler_hits_daily</c> and crawl times of <c>page_index_states</c>
/// through <see cref="ICrawlerHitWriter"/> (architecture section 9.7, item 2). There is no timer and no background
/// service (TECH-4): the first crawler request after <c>CrawlerLogs:Recorder:FlushIntervalSeconds</c> starts one flush that
/// the request does not await, and the application stopping starts a last one without lookups, waited for at most
/// <c>CrawlerLogs:Recorder:ShutdownFlushSeconds</c>.
/// </summary>
public sealed partial class CrawlerHitFlusher
{
    /// <summary>The crawler name of a hit that failed verification (data model section 2.4).</summary>
    public const string UnverifiedCrawlerName = "Unverified";

    /// <summary>The page type of a path without a <c>page_index_states</c> row or beyond the paths looked up.</summary>
    public const string OtherPageType = "Other";

    /// <summary>The crawler whose verified requests move <c>page_index_states.last_crawled_at_utc</c> (decision SEO-8).</summary>
    public const string LastCrawledCrawlerName = "Googlebot";

    private static readonly TimeSpan StoppingRetryDelay = TimeSpan.FromMilliseconds(10);

    private readonly CrawlerHitQueue queue;
    private readonly ICrawlerVerifier verifier;
    private readonly ICrawlerHitWriter writer;
    private readonly IOptions<CrawlerHitRecorderOptions> options;
    private readonly TimeProvider timeProvider;
    private readonly ILogger<CrawlerHitFlusher> logger;
    private readonly List<CrawlerHitAggregate> pendingAggregates = [];
    private readonly Dictionary<string, DateTime> pendingCrawledPages = new(StringComparer.Ordinal);
    private long lastFlushTimestamp;
    private int flushRunning;

    public CrawlerHitFlusher(
        CrawlerHitQueue queue,
        ICrawlerVerifier verifier,
        ICrawlerHitWriter writer,
        IOptions<CrawlerHitRecorderOptions> options,
        TimeProvider timeProvider,
        IHostApplicationLifetime lifetime,
        ILogger<CrawlerHitFlusher> logger)
    {
        ArgumentNullException.ThrowIfNull(lifetime);

        this.queue = queue;
        this.verifier = verifier;
        this.writer = writer;
        this.options = options;
        this.timeProvider = timeProvider;
        this.logger = logger;
        lastFlushTimestamp = timeProvider.GetTimestamp();
        lifetime.ApplicationStopping.Register(FlushBeforeStopping);
    }

    /// <summary>
    /// Called after a crawler request was queued. When the interval has passed since the last flush and no flush is running,
    /// starts one flush that is not awaited and returns it; otherwise returns null.
    /// </summary>
    public Task<bool>? StartFlushIfDue()
    {
        var interval = TimeSpan.FromSeconds(options.Value.FlushIntervalSeconds);
        if (timeProvider.GetElapsedTime(Interlocked.Read(ref lastFlushTimestamp)) < interval
            || Volatile.Read(ref flushRunning) != 0)
        {
            return null;
        }

        return Task.Run(() => FlushAsync(allowLookups: true, CancellationToken.None));
    }

    /// <summary>
    /// Runs one flush. Returns false, doing nothing, when another flush is running. A failed write is logged at
    /// <c>Warning</c> and what it would have written is kept and merged into the next flush.
    /// </summary>
    [SuppressMessage("Design", "CA1031:Do not catch general exception types", Justification = "A failed flush must never reach a request; it is logged and retried.")]
    public async Task<bool> FlushAsync(bool allowLookups, CancellationToken cancellationToken)
    {
        if (Interlocked.CompareExchange(ref flushRunning, 1, 0) != 0)
        {
            return false;
        }

        try
        {
            Interlocked.Exchange(ref lastFlushTimestamp, timeProvider.GetTimestamp());
            var entries = queue.Drain();
            var droppedCount = queue.TakeDroppedCount();

            var verified = await VerifyAsync(entries, allowLookups, cancellationToken);
            var pageTypes = await FindPageTypesAsync(verified.Entries, cancellationToken);

            var aggregates = CrawlerHitAggregation.Aggregate(
                verified.Entries,
                path => pageTypes.TryGetValue(path, out var pageType) ? pageType : OtherPageType);
            var crawledPages = verified.Entries
                .Where(entry => entry.CrawlerName == LastCrawledCrawlerName)
                .GroupBy(entry => entry.Path, StringComparer.Ordinal)
                .ToDictionary(group => group.Key, group => group.Max(entry => entry.RequestedAtUtc), StringComparer.Ordinal);

            await WriteAggregatesAsync(aggregates, cancellationToken);
            await WriteCrawledPagesAsync(crawledPages, cancellationToken);

            if ((entries.Count > 0 || droppedCount > 0) && logger.IsEnabled(LogLevel.Information))
            {
                var entriesPerCrawler = DescribeEntriesPerCrawler(verified.Entries);
                LogFlush(logger, entriesPerCrawler, verified.UnverifiedCount, droppedCount, verified.NotCheckedCount, pageTypes.Count);
            }

            return true;
        }
        finally
        {
            Interlocked.Exchange(ref flushRunning, 0);
        }
    }

    private async Task<VerifiedEntries> VerifyAsync(IReadOnlyList<CrawlerHitEntry> entries, bool allowLookups, CancellationToken cancellationToken)
    {
        var results = new Dictionary<(string CrawlerName, IPAddress Address), CrawlerVerificationResult>();
        var kept = new List<CrawlerHitEntry>(entries.Count);
        var unverifiedCount = 0;
        var notCheckedCount = 0;
        foreach (var entry in entries)
        {
            CrawlerVerificationResult result;
            if (entry.ClientAddress is null)
            {
                result = CrawlerVerificationResult.Failed;
            }
            else if (!results.TryGetValue((entry.CrawlerName, entry.ClientAddress), out result))
            {
                result = await verifier.VerifyAsync(entry.CrawlerName, entry.ClientAddress, allowLookups, cancellationToken);
                results[(entry.CrawlerName, entry.ClientAddress)] = result;
            }

            switch (result)
            {
                case CrawlerVerificationResult.Verified:
                    kept.Add(entry);
                    break;
                case CrawlerVerificationResult.Failed:
                    unverifiedCount++;
                    kept.Add(entry with { CrawlerName = UnverifiedCrawlerName });
                    break;
                default:
                    notCheckedCount++;
                    break;
            }
        }

        return new VerifiedEntries(kept, unverifiedCount, notCheckedCount);
    }

    [SuppressMessage("Design", "CA1031:Do not catch general exception types", Justification = "Without page types the hits are still counted, under Other.")]
    private async Task<IReadOnlyDictionary<string, string>> FindPageTypesAsync(IReadOnlyList<CrawlerHitEntry> entries, CancellationToken cancellationToken)
    {
        var paths = entries
            .Select(entry => entry.Path)
            .Distinct(StringComparer.Ordinal)
            .Take(options.Value.MaximumPathsPerFlush)
            .ToList();
        if (paths.Count == 0)
        {
            return new Dictionary<string, string>(StringComparer.Ordinal);
        }

        try
        {
            return await writer.GetPageTypesAsync(paths, cancellationToken);
        }
        catch (Exception exception) when (exception is not OperationCanceledException || !cancellationToken.IsCancellationRequested)
        {
            LogPageTypesFailed(logger, exception);
            return new Dictionary<string, string>(StringComparer.Ordinal);
        }
    }

    [SuppressMessage("Design", "CA1031:Do not catch general exception types", Justification = "A failed write is kept for the next flush.")]
    private async Task WriteAggregatesAsync(IReadOnlyList<CrawlerHitAggregate> aggregates, CancellationToken cancellationToken)
    {
        var toWrite = CrawlerHitAggregation.Merge(pendingAggregates.Concat(aggregates));
        pendingAggregates.Clear();
        if (toWrite.Count == 0)
        {
            return;
        }

        try
        {
            await writer.AddAsync(toWrite, cancellationToken);
        }
        catch (Exception exception)
        {
            pendingAggregates.AddRange(toWrite);
            LogAggregatesWriteFailed(logger, toWrite.Count, exception);
        }
    }

    [SuppressMessage("Design", "CA1031:Do not catch general exception types", Justification = "A failed write is kept for the next flush.")]
    private async Task WriteCrawledPagesAsync(IReadOnlyDictionary<string, DateTime> crawledPages, CancellationToken cancellationToken)
    {
        foreach (var (path, crawledAtUtc) in crawledPages)
        {
            if (!pendingCrawledPages.TryGetValue(path, out var existing) || existing < crawledAtUtc)
            {
                pendingCrawledPages[path] = crawledAtUtc;
            }
        }

        if (pendingCrawledPages.Count == 0)
        {
            return;
        }

        var toWrite = pendingCrawledPages
            .OrderBy(page => page.Key, StringComparer.Ordinal)
            .Select(page => new CrawledPage(page.Key, page.Value))
            .ToList();
        try
        {
            await writer.AdvanceLastCrawledAsync(toWrite, cancellationToken);
            pendingCrawledPages.Clear();
        }
        catch (Exception exception)
        {
            LogCrawledPagesWriteFailed(logger, toWrite.Count, exception);
        }
    }

    private static string DescribeEntriesPerCrawler(IReadOnlyList<CrawlerHitEntry> entries) =>
        string.Join(
            ", ",
            entries
                .GroupBy(entry => entry.CrawlerName, StringComparer.Ordinal)
                .OrderBy(group => group.Key, StringComparer.Ordinal)
                .Select(group => string.Create(CultureInfo.InvariantCulture, $"{group.Key}={group.Count()}")));

    [SuppressMessage("Design", "CA1031:Do not catch general exception types", Justification = "The application is stopping; a failed last flush loses only the entries held, which is accepted.")]
    private void FlushBeforeStopping()
    {
        var timeout = TimeSpan.FromSeconds(options.Value.ShutdownFlushSeconds);
        using var cancellation = new CancellationTokenSource(timeout);
        try
        {
            // The stopping callback is synchronous; waiting here, at most the timeout, lets the last flush finish.
            Task.Run(() => FlushWhenFreeAsync(cancellation.Token)).Wait(timeout);
        }
        catch (Exception exception)
        {
            LogLastFlushFailed(logger, exception);
        }
    }

    private async Task FlushWhenFreeAsync(CancellationToken cancellationToken)
    {
        while (!await FlushAsync(allowLookups: false, cancellationToken))
        {
            await Task.Delay(StoppingRetryDelay, cancellationToken);
        }
    }

    [LoggerMessage(EventId = 1, Level = LogLevel.Information, Message = "Crawler hit flush: entries per crawler {EntriesPerCrawler}; {UnverifiedCount} unverified, {DroppedCount} dropped, {NotCheckedCount} not checked, {ResolvedPathCount} paths resolved.")]
    private static partial void LogFlush(ILogger logger, string entriesPerCrawler, int unverifiedCount, long droppedCount, int notCheckedCount, int resolvedPathCount);

    [LoggerMessage(EventId = 2, Level = LogLevel.Warning, Message = "The crawler hit aggregates ({AggregateCount}) could not be added to crawler_hits_daily; they are kept for the next flush.")]
    private static partial void LogAggregatesWriteFailed(ILogger logger, int aggregateCount, Exception exception);

    [LoggerMessage(EventId = 3, Level = LogLevel.Warning, Message = "The crawl times of {PageCount} pages could not be written to page_index_states; they are kept for the next flush.")]
    private static partial void LogCrawledPagesWriteFailed(ILogger logger, int pageCount, Exception exception);

    [LoggerMessage(EventId = 4, Level = LogLevel.Warning, Message = "The page types of the crawled paths could not be read; this flush counts them as Other.")]
    private static partial void LogPageTypesFailed(ILogger logger, Exception exception);

    [LoggerMessage(EventId = 5, Level = LogLevel.Warning, Message = "The last crawler hit flush did not finish before the application stopped.")]
    private static partial void LogLastFlushFailed(ILogger logger, Exception exception);

    private sealed record VerifiedEntries(IReadOnlyList<CrawlerHitEntry> Entries, int UnverifiedCount, int NotCheckedCount);
}
