namespace VirtualEconomyIndex.Data.Queries.Catalogue;

/// <summary>The case page (data model section 7, row <c>ContainerPage</c>; product specification section 3.6).</summary>
public interface IContainerPageQuery
{
    /// <summary>
    /// Returns the container whose item has the slug <paramref name="containerSlug"/>, with its key, its contents by rarity
    /// tier with odds and prices, its newest valuation and 90 days of valuation history, or <c>null</c> when the game does
    /// not exist or the item is not a container. A <c>Hidden</c> page is returned; the page decides the status.
    /// </summary>
    Task<ContainerPageReadModel?> GetAsync(string gameSlug, string containerSlug, CancellationToken cancellationToken);
}
