namespace VirtualEconomyIndex.Data.Queries.Catalogue;

/// <summary>All collections of a game with item count and total value (data model section 7, row <c>CollectionList</c>; product specification section 3.7).</summary>
public interface ICollectionListQuery
{
    /// <summary>
    /// Returns every collection of a game, newest release first, then by name. Returns <c>null</c> when the game does not exist;
    /// a game without collections returns an empty list.
    /// </summary>
    Task<CollectionListReadModel?> GetAsync(string gameSlug, CancellationToken cancellationToken);
}
