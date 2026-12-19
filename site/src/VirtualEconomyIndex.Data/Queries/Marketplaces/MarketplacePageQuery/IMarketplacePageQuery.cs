#pragma warning disable IDE0130 // The namespace is the project name plus the area folder (conventions of workstream DAT).
namespace VirtualEconomyIndex.Data.Queries.Marketplaces;

/// <summary>One marketplace profile: fees, coverage, where it is cheapest and its editorial page (product specification section 3.12).</summary>
public interface IMarketplacePageQuery
{
    /// <summary>The profile of the displayed marketplace with this slug; <c>null</c> when the slug is unknown or the marketplace is not displayed.</summary>
    Task<MarketplacePageReadModel?> GetAsync(string marketplaceSlug, CancellationToken cancellationToken);
}
