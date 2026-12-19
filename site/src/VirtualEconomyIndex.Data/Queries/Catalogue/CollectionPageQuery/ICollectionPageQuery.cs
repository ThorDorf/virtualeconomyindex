namespace VirtualEconomyIndex.Data.Queries.Catalogue;

/// <summary>The collection page (data model section 7, row <c>CollectionPage</c>; product specification section 3.7).</summary>
public interface ICollectionPageQuery
{
    /// <summary>
    /// Returns the collection with the slug <paramref name="collectionSlug"/> of the game, with its items by rarity tier and
    /// their reference prices, or <c>null</c> when the game or the collection does not exist. A <c>Hidden</c> page is
    /// returned; the page decides the status.
    /// </summary>
    Task<CollectionPageReadModel?> GetAsync(string gameSlug, string collectionSlug, CancellationToken cancellationToken);
}
