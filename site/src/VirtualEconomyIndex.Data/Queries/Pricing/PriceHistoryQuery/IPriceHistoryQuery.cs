#pragma warning disable IDE0130 // The namespace is the project name plus the area folder (conventions of workstream DAT).
namespace VirtualEconomyIndex.Data.Queries.Pricing;

/// <summary>Ordered price history points of a variant for charts, the API and data export (data model section 7).</summary>
public interface IPriceHistoryQuery
{
    /// <summary>
    /// The points from the bucket that contains <paramref name="fromUtc"/> to the bucket that contains <paramref name="toUtc"/>,
    /// oldest first, gaps carried forward; <c>null</c> when the variant does not exist. Without a marketplace the history is
    /// the reference price, with one the history of that marketplace. Throws <see cref="ArgumentOutOfRangeException"/> when
    /// <paramref name="fromUtc"/> is not before <paramref name="toUtc"/>.
    /// </summary>
    Task<PriceHistoryReadModel?> GetAsync(
        int variantIdentifier,
        short? marketplaceIdentifier,
        DateTime fromUtc,
        DateTime toUtc,
        PriceHistoryGranularity granularity,
        CancellationToken cancellationToken);

    /// <summary>The first day with a daily close of the reference price, or <c>null</c> when there is none or the variant does not exist.</summary>
    Task<DateOnly?> GetFirstDayAsync(int variantIdentifier, CancellationToken cancellationToken);
}
