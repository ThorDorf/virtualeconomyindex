namespace VirtualEconomyIndex.Web.Features.Affiliates.Destinations;

/// <summary>Reads the stored marketplace and listing URL (data model section 2.2).</summary>
public interface IAffiliateMarketplaceStore
{
    /// <summary>The displayed marketplace with that slug, or <c>null</c>.</summary>
    Task<AffiliateMarketplaceRecord?> FindAsync(string marketplaceSlug, int? variantIdentifier, CancellationToken cancellationToken);
}
