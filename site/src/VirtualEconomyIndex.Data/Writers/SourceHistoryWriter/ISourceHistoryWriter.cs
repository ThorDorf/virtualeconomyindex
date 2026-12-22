using VirtualEconomyIndex.Domain.SourceHistory;

#pragma warning disable IDE0130 // Namespace is the project plus the area folder only (task convention 1).
namespace VirtualEconomyIndex.Data.Writers;
#pragma warning restore IDE0130

/// <summary>
/// Set-based upserts of imported history (decision DATA-10). Each call writes at most <c>Data:BulkInsertRowsPerStatement</c>
/// rows per statement, each statement in its own short transaction. Repeating a call with the same rows leaves the same rows.
/// </summary>
public interface ISourceHistoryWriter
{
    /// <summary>
    /// Writes daily prices into <c>source_price_daily</c>. A repeated import of the same variant, source, day and price kind
    /// replaces the price, currency, volume and import time.
    /// </summary>
    Task UpsertDailyAsync(IReadOnlyList<SourcePriceDaily> rows, CancellationToken cancellationToken);

    /// <summary>
    /// Writes window statistics into <c>source_sales_statistics</c>. A repeated import of the same variant, source and window
    /// replaces every value column.
    /// </summary>
    Task UpsertStatisticsAsync(IReadOnlyList<SourceSalesStatistic> rows, CancellationToken cancellationToken);

    /// <summary>
    /// Finds the variant identifiers of market hash names in one game. Names that are not found are left out of the result
    /// (ordinal comparison).
    /// </summary>
    Task<IReadOnlyDictionary<string, long>> GetVariantIdentifiersAsync(
        string gameSlug,
        IReadOnlyCollection<string> marketHashNames,
        CancellationToken cancellationToken);
}
