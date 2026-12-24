namespace VirtualEconomyIndex.Data.Queries.Catalogue;

/// <summary>Reads the prices of the skins that a loadout can be made of.</summary>
public interface ILoadoutQuery
{
    /// <summary>
    /// The named versions of the named items, each with a served page, a picture and a price from at least <paramref name="minimumMarketplaceCount"/>
    /// marketplaces that was calculated after <paramref name="calculatedSinceUtc"/>.
    /// </summary>
    Task<IReadOnlyList<LoadoutPriceReadModel>> GetAsync(
        short gameIdentifier,
        IReadOnlyCollection<string> itemSlugs,
        IReadOnlyCollection<string> variantSlugs,
        int minimumMarketplaceCount,
        DateTime calculatedSinceUtc,
        CancellationToken cancellationToken);
}
