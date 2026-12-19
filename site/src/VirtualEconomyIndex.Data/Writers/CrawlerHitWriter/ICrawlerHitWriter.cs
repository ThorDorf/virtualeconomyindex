#pragma warning disable IDE0130 // Namespace is the project plus the area folder only (task convention 1).
namespace VirtualEconomyIndex.Data.Writers;
#pragma warning restore IDE0130

/// <summary>
/// Writes what the crawler hit recorder collects (architecture section 9.7, "Crawler hit recorder"; decision SEO-8). Every call
/// is set-based, in statements of at most <c>Data:BulkInsertRowsPerStatement</c> (1,000) rows. Nothing about the client is
/// received or stored.
/// </summary>
public interface ICrawlerHitWriter
{
    /// <summary>
    /// Finds the page type of each path by exact (ordinal) match on <c>page_index_states.url_path</c>. Returns only the paths
    /// found. An empty input sends no statement.
    /// </summary>
    Task<IReadOnlyDictionary<string, string>> GetPageTypesAsync(IReadOnlyCollection<string> urlPaths, CancellationToken cancellationToken);

    /// <summary>
    /// Adds the aggregates of one flush to <c>crawler_hits_daily</c>: request count and bytes are added, the median becomes the
    /// request-weighted mean of the stored and the new median, the 95th percentile the larger of the two (architecture section
    /// 9.7, item 3). Each statement of at most 1,000 rows is its own short transaction. This is not idempotent: the same call
    /// twice doubles the counts. The recorder never repeats a flush, so this is the expected behaviour. Aggregates with a
    /// request count below 1 are skipped.
    /// </summary>
    /// <exception cref="ArgumentException">A crawler name is longer than 50 characters or a page type longer than 32; nothing is written.</exception>
    Task AddAsync(IReadOnlyList<CrawlerHitAggregate> aggregates, CancellationToken cancellationToken);

    /// <summary>
    /// Moves <c>page_index_states.last_crawled_at_utc</c> forward to the given times (whole seconds). The time never moves
    /// backwards and a null value is set; paths without a row change nothing.
    /// </summary>
    Task AdvanceLastCrawledAsync(IReadOnlyCollection<CrawledPage> pages, CancellationToken cancellationToken);
}
