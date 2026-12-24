namespace VirtualEconomyIndex.Data.Queries.Catalogue;

/// <summary>Reads one page of the HTML sitemap of released item pages (data model section 7, row <c>AllItemsPage</c>; URL <c>/{game}/all-items/</c>).</summary>
public interface IAllItemsPageQuery
{
    /// <summary>
    /// Returns page <paramref name="pageNumber"/> (counting from 1) of the served items that <paramref name="filter"/> lets through, in <paramref name="order"/>.
    /// Returns <c>null</c> when the game does not exist or when the page is beyond the last page; page 1 is returned even when empty.
    /// </summary>
    Task<AllItemsPageReadModel?> GetAsync(string gameSlug, AllItemsSort order, AllItemsFilter filter, int pageNumber, CancellationToken cancellationToken);

    /// <summary>
    /// What the list can be narrowed down to, with the number of items behind every choice while <paramref name="filter"/> holds.
    /// Returns <c>null</c> when the game does not exist or has no items of the chosen kind.
    /// </summary>
    Task<AllItemsChoicesReadModel?> GetChoicesAsync(string gameSlug, AllItemsFilter filter, CancellationToken cancellationToken);
}
