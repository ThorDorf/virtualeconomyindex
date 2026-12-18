#pragma warning disable IDE0130 // The namespace is the project name plus the area folder (conventions of workstream DAT).
namespace VirtualEconomyIndex.Data.Queries.Pricing;

/// <summary>The neutral marketplace table of a variant, ordered by total buyer price (PROD-1, MON-5).</summary>
public interface IMarketplaceComparisonQuery
{
    /// <summary>
    /// The displayed marketplaces with a price that is not expired, cheapest total buyer price first; <c>null</c> when the
    /// variant does not exist, an empty row list when it has no such price.
    /// </summary>
    Task<MarketplaceComparisonReadModel?> GetAsync(int variantIdentifier, CancellationToken cancellationToken);
}
