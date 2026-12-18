namespace VirtualEconomyIndex.Data.Queries.Catalogue;

/// <summary>The canonical item page (data model section 7, row <c>ItemPage</c>; product specification section 3.4).</summary>
public interface IItemPageQuery
{
    /// <summary>
    /// Returns the item with every variant and its numbers, where the item is found, its index memberships and related items,
    /// or <c>null</c> when the game or the item does not exist. A <c>Hidden</c> item is returned; the page decides the status.
    /// </summary>
    Task<ItemPageReadModel?> GetAsync(string gameSlug, string itemSlug, CancellationToken cancellationToken);
}
