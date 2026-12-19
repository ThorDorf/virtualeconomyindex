using VirtualEconomyIndex.Domain.Indexes;

#pragma warning disable IDE0130
namespace VirtualEconomyIndex.Data.Queries.Indexes;
#pragma warning restore IDE0130

/// <summary>Ordered capitalisation snapshots of a game, item class or category (data model section 7).</summary>
public interface IMarketCapitalisationQuery
{
    /// <summary>
    /// Returns the snapshots of the scope between <paramref name="fromUtc"/> and <paramref name="toUtc"/> (both inclusive), ascending by
    /// time. When <paramref name="dailyClosesOnly"/> is <c>true</c>, only the daily closes are returned. Returns an empty list when the
    /// scope has snapshots but none in the range, and <c>null</c> when the scope has no snapshot at all.
    /// </summary>
    Task<MarketCapitalisationReadModel?> GetAsync(
        CapitalisationScopeType scopeType,
        int scopeIdentifier,
        DateTime fromUtc,
        DateTime toUtc,
        bool dailyClosesOnly,
        CancellationToken cancellationToken);
}
