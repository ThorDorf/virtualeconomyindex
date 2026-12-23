namespace VirtualEconomyIndex.Data.Queries.Catalogue;

/// <summary>Reads one page of the HTML sitemap of released item pages (data model section 7, row <c>AllItemsPage</c>; URL <c>/{game}/all-items/</c>).</summary>
public interface IAllItemsPageQuery
{
    /// <summary>
    /// Returns page <paramref name="pageNumber"/> (counting from 1) of the items whose page state is <c>Indexable</c>, in <paramref name="order"/> and then by identifier.
    /// Returns <c>null</c> when the game does not exist or when the page is beyond the last page; page 1 is returned even when empty.
    /// </summary>
    Task<AllItemsPageReadModel?> GetAsync(string gameSlug, AllItemsSort order, int pageNumber, CancellationToken cancellationToken);
}
