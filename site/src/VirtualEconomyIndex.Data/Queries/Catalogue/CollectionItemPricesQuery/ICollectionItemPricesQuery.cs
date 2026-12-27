#pragma warning disable IDE0130 // The namespace is the project name plus the area folder (conventions of workstream DAT).
namespace VirtualEconomyIndex.Data.Queries.Catalogue;

/// <summary>The current prices of the items of several collections at once.</summary>
public interface ICollectionItemPricesQuery
{
    /// <summary>
    /// Every item of the collections, and the items named by themselves, that has a price now, with its close on <paramref name="thenDate"/>.
    /// Cached until the next prices of the game.
    /// </summary>
    Task<CollectionItemPricesReadModel?> GetAsync(
        string gameSlug,
        IReadOnlyCollection<string> collectionSlugs,
        IReadOnlyCollection<string> itemSlugs,
        DateOnly thenDate,
        CancellationToken cancellationToken);
}
