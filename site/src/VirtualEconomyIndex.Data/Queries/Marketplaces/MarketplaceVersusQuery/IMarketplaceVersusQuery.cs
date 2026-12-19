#pragma warning disable IDE0130 // The namespace is the project name plus the area folder (conventions of workstream DAT).
namespace VirtualEconomyIndex.Data.Queries.Marketplaces;

/// <summary>Two marketplaces side by side: fees, overlap and price difference (product specification section 3.13).</summary>
public interface IMarketplaceVersusQuery
{
    /// <summary>
    /// The comparison of two displayed marketplaces; <c>null</c> when either slug is unknown, the marketplace is not
    /// displayed, or both slugs are the same.
    /// </summary>
    Task<MarketplaceVersusReadModel?> GetAsync(string firstSlug, string secondSlug, CancellationToken cancellationToken);
}
