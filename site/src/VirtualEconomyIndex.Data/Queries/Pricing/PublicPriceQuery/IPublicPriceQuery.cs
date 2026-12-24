#pragma warning disable IDE0130 // The namespace is the project name plus the area folder (conventions of workstream DAT).
namespace VirtualEconomyIndex.Data.Queries.Pricing;

/// <summary>
/// The figures that may be passed on through the free data interface (decision DATA-5): our own reference price and its
/// daily closes. A price is given only when it is calculated from enough marketplaces to be our figure and not the price
/// list of one of them, and imported history is never given. Only games priced in United States dollars are read.
/// </summary>
public interface IPublicPriceQuery
{
    /// <summary>One page of the items that have a page on the site, in a fixed order, with the price of their default version.</summary>
    Task<PublicPriceListReadModel> GetItemsAsync(string gameSlug, PagedRequest page, int minimumMarketplaces, CancellationToken cancellationToken);

    /// <summary>One item with every version, or null when no page of it is served.</summary>
    Task<PublicItemReadModel?> GetItemAsync(string gameSlug, string itemSlug, int minimumMarketplaces, CancellationToken cancellationToken);

    /// <summary>The daily closes of a version from <paramref name="firstDay"/> to <paramref name="lastDay"/>, oldest first; empty when there are none.</summary>
    Task<IReadOnlyList<PublicCloseReadModel>> GetClosesAsync(
        int variantIdentifier,
        DateOnly firstDay,
        DateOnly lastDay,
        int minimumMarketplaces,
        CancellationToken cancellationToken);

    /// <summary>
    /// The next <paramref name="count"/> current prices of a game after <paramref name="afterVariantIdentifier"/>, in the order of the variants.
    /// Fewer than <paramref name="count"/> means that there are no more. A price that is only the last known one is left out.
    /// </summary>
    Task<IReadOnlyList<NamedPriceReadModel>> GetNamedPricesAsync(string gameSlug, int afterVariantIdentifier, int count, int minimumMarketplaces, CancellationToken cancellationToken);
}
