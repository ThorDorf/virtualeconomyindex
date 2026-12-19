#pragma warning disable IDE0130 // The namespace is the project name plus the area folder (conventions of workstream DAT).
namespace VirtualEconomyIndex.Data.Queries.Marketplaces;

/// <summary>Reads the displayed marketplaces with fees, coverage and cheapest share (data model section 7, row <c>MarketplaceList</c>).</summary>
public interface IMarketplaceListQuery
{
    /// <summary>Returns the displayed marketplaces ordered by name. The result is never <c>null</c>; it is empty when none is displayed.</summary>
    Task<MarketplaceListReadModel> GetAsync(CancellationToken cancellationToken);
}
