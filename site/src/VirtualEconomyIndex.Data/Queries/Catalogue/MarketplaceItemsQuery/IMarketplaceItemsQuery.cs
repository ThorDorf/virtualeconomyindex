#pragma warning disable IDE0130 // The namespace is the project name plus the area folder (conventions of workstream DAT).
namespace VirtualEconomyIndex.Data.Queries.Catalogue;

/// <summary>Finds the items behind the identifiers that a marketplace uses.</summary>
public interface IMarketplaceItemsQuery
{
    /// <summary>The items of the game that are shown on the site, by the identifier of the marketplace; an unknown identifier is left out.</summary>
    Task<IReadOnlyDictionary<string, MarketplaceItemReadModel>> GetAsync(string gameSlug, string marketplaceSlug, IReadOnlyCollection<string> externalItemIdentifiers, CancellationToken cancellationToken);
}
