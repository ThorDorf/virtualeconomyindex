using VirtualEconomyIndex.Data.Queries.Catalogue;

namespace VirtualEconomyIndex.Web.Pages.LeftTheArmory;

/// <summary>What Valve marked as last chance, with its price on the day of comparison and now.</summary>
public sealed class ArmoryLastChance
{
    public ArmoryLastChance(CollectionItemPricesReadModel prices, ArmoryLastChanceOptions options)
    {
        ArgumentNullException.ThrowIfNull(prices);
        ArgumentNullException.ThrowIfNull(options);
        Groups =
        [
            .. prices.Items
                .GroupBy(item => item.GroupSlug)
                .Select(group => GroupOf([.. group], options))
                .OrderByDescending(group => group.Now),
        ];
        Movers =
        [
            .. prices.Items
                .Where(item => item.Price >= options.MoverMinimumPrice
                    && item.MarketplaceCount >= options.MoverMinimumMarketplaces
                    && Math.Abs(item.ChangePercent24Hours ?? 0) >= options.MoverMinimumChangePercent)
                .OrderByDescending(item => Math.Abs(item.ChangePercent24Hours!.Value))
                .ThenBy(item => item.Slug, StringComparer.Ordinal)
                .Take(options.MoverCount),
        ];
    }

    /// <summary>The dearest collection first.</summary>
    public IReadOnlyList<ArmoryLastChanceGroup> Groups { get; }

    public IReadOnlyList<CollectionItemPriceReadModel> Movers { get; }

    private static ArmoryLastChanceGroup GroupOf(List<CollectionItemPriceReadModel> items, ArmoryLastChanceOptions options)
    {
        var dearest = items.MaxBy(item => item.Price)!;
        var compared = items.Where(item => item.PriceThen is > 0).ToList();
        var isComparable = compared.Count >= items.Count * options.MinimumItemsShare;

        // Only the items with both prices count, so that a missing one is no change.
        return new ArmoryLastChanceGroup(
            dearest.GroupName,
            options.CaseSlugs.Contains(dearest.GroupSlug) ? $"/{options.GameSlug}/cases/{dearest.GroupSlug}/" : $"/{options.GameSlug}/collections/{dearest.GroupSlug}/",
            dearest.ImageSourceUrl,
            items.Count,
            isComparable ? compared.Sum(item => item.PriceThen!.Value) : null,
            (isComparable ? compared : items).Sum(item => item.Price));
    }
}

/// <summary>One collection, or the case.</summary>
/// <param name="Name">Its name.</param>
/// <param name="Path">Its page.</param>
/// <param name="Picture">The picture of its dearest item.</param>
/// <param name="ItemCount">The number of its items with a price.</param>
/// <param name="Before">What one of each cost on the day of comparison, or null where too few prices of that day are known.</param>
/// <param name="Now">What the same items cost now.</param>
public sealed record ArmoryLastChanceGroup(string Name, string Path, string? Picture, int ItemCount, decimal? Before, decimal Now)
{
    public decimal? ChangePercent => Before is { } before ? ((Now / before) - 1) * 100 : null;
}
