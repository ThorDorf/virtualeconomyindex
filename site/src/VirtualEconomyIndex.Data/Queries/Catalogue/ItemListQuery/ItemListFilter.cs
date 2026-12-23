namespace VirtualEconomyIndex.Data.Queries.Catalogue;

/// <summary>
/// The filters a list offers: rarity and price range. Exterior, StatTrak and collection filters are not offered because
/// they would need JSON (data model section 0). The prices are reference prices of the default variant.
/// </summary>
public sealed record ItemListFilter(string? RarityKey, decimal? MinimumPrice, decimal? MaximumPrice)
{
    /// <summary>Leaves out the sealed products of a card game, such as booster boxes.</summary>
    public bool WithoutSealedProducts { get; init; }

    /// <summary>Leaves out items that changed by more than this in 30 days, because one odd sale moves the price of a rare item that far.</summary>
    public decimal? MaximumChangePercent30Days { get; init; }

    /// <summary>Only the item with the highest price of every category, among those within the price limits.</summary>
    public bool OnlyDearestOfCategory { get; init; }

    /// <summary>Whether the filter is one of the site's own and not typed by a visitor, so that its lists may be cached.</summary>
    public bool IsFixed { get; init; }
}
