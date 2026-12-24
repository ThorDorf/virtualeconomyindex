namespace VirtualEconomyIndex.Ingestion.History.Contract;

/// <summary>
/// A source of published price history (decision DATA-10). A client either serves a daily series for one item
/// (<see cref="SupportsPerItemSeries"/> true) or window statistics for a whole game in one call, or both.
/// It never touches the database; storing is the job of the import (ING-062).
/// </summary>
public interface ISourceHistoryClient
{
    /// <summary>The source name, the same value as the connector name in <c>Connectors:&lt;SourceName&gt;</c>.</summary>
    string SourceName { get; }

    /// <summary>True when <see cref="GetDailySeriesAsync"/> returns a series for one item.</summary>
    bool SupportsPerItemSeries { get; }

    /// <summary>The daily series of one item. A client with no per-item series throws <see cref="NotSupportedException"/>.</summary>
    Task<IReadOnlyList<SourceDailyPoint>> GetDailySeriesAsync(string gameSlug, string marketHashName, CancellationToken cancellationToken);

    /// <summary>
    /// Every daily series in the answer for one item, by market hash name: a source that answers with related items too overrides this, so
    /// that the import stores them without a request of their own.
    /// </summary>
    async Task<IReadOnlyDictionary<string, IReadOnlyList<SourceDailyPoint>>> GetDailySeriesWithRelatedAsync(string gameSlug, string marketHashName, CancellationToken cancellationToken) =>
        new Dictionary<string, IReadOnlyList<SourceDailyPoint>>(StringComparer.Ordinal)
        {
            [marketHashName] = await GetDailySeriesAsync(gameSlug, marketHashName, cancellationToken).ConfigureAwait(false),
        };

    /// <summary>Everything the answer for one item holds that the import stores; one request, like <see cref="GetDailySeriesWithRelatedAsync"/>.</summary>
    async Task<SourceItemHistory> GetItemHistoryAsync(string gameSlug, string marketHashName, CancellationToken cancellationToken) =>
        new(await GetDailySeriesWithRelatedAsync(gameSlug, marketHashName, cancellationToken).ConfigureAwait(false));

    /// <summary>The window statistics of every item of a game, from one call.</summary>
    Task<IReadOnlyList<SourceWindowStatistic>> GetWindowStatisticsAsync(string gameSlug, CancellationToken cancellationToken);
}
