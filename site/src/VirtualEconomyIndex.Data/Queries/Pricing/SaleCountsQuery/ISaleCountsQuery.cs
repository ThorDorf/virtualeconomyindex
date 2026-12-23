#pragma warning disable IDE0130 // The namespace is the project name plus the area folder (conventions of workstream DAT).
namespace VirtualEconomyIndex.Data.Queries.Pricing;

/// <summary>How often items were sold on one marketplace, from the daily sales it publishes.</summary>
public interface ISaleCountsQuery
{
    /// <summary>The current reference price of the default variants of a game that have a picture, those with the highest value for sale first.</summary>
    Task<IReadOnlyDictionary<int, decimal>> GetPricesAsync(string gameSlug, decimal minimumPrice, int minimumMarketplaceCount, int maximumCount, CancellationToken cancellationToken);

    /// <summary>The newest day from <paramref name="oldest"/> on with a sale of each variant. A variant without one is left out.</summary>
    Task<IReadOnlyDictionary<int, DateOnly>> GetNewestSaleDatesAsync(IReadOnlyCollection<int> variantIdentifiers, string sourceName, DateOnly oldest, CancellationToken cancellationToken);

    /// <summary>The units of each variant sold from <paramref name="first"/> to <paramref name="last"/>, both included. A variant without a sale is left out.</summary>
    Task<IReadOnlyDictionary<int, int>> GetSaleCountsAsync(IReadOnlyCollection<int> variantIdentifiers, string sourceName, DateOnly first, DateOnly last, CancellationToken cancellationToken);
}
