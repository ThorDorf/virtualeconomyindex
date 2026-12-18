namespace VirtualEconomyIndex.Data.Queries.Catalogue;

/// <summary>One page of a category or weapon list with prices (data model section 7, row <c>ItemList</c>; product specification section 3.3).</summary>
public interface IItemListQuery
{
    /// <summary>
    /// Returns one page of the items of a category and its descendants, or of the whole game when
    /// <paramref name="categoryPath"/> is <c>null</c>. Returns <c>null</c> when the game or the category does not exist.
    /// A filter that matches nothing returns an empty list with a total count of 0, never <c>null</c>.
    /// </summary>
    Task<ItemListReadModel?> GetAsync(
        string gameSlug,
        string? categoryPath,
        ItemListFilter filter,
        ItemListSort sort,
        PagedRequest page,
        CancellationToken cancellationToken);
}
