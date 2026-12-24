namespace VirtualEconomyIndex.Data.Queries.Catalogue;

/// <summary>
/// The filters a list offers: rarity, price range and variant. StatTrak and collection filters are not offered because
/// they would need JSON (data model section 0). The prices are reference prices of the default variant unless one is chosen.
/// The three name filters read what the names say, as in <c>Sticker | Fnatic (Foil) | Cologne 2014</c>, because the
/// catalogue has no column for it. They ignore case, because the game itself writes a team in more than one way.
/// </summary>
/// <param name="RarityKey">The rarity of the item: a key of <c>rarities</c>, or the name printed on a trading card.</param>
/// <param name="MinimumPrice">The lowest price.</param>
/// <param name="MaximumPrice">The highest price.</param>
/// <param name="NameSubject">What the item shows, <c>Fnatic</c> in the example.</param>
/// <param name="NameFinish">The first word in brackets, <c>Foil</c> in the example.</param>
/// <param name="NameEnding">The last part, <c>Cologne 2014</c> in the example.</param>
/// <param name="OnlyWeeklyGainers">Only the items on the calculated list of gainers over 7 days, which leaves out what is rarely traded.</param>
public sealed record ItemListFilter(
    string? RarityKey,
    decimal? MinimumPrice,
    decimal? MaximumPrice,
    string? NameSubject = null,
    string? NameFinish = null,
    string? NameEnding = null,
    bool OnlyWeeklyGainers = false)
{
    /// <summary>
    /// The variant whose price the list shows instead of that of the default one, such as <c>field-tested</c>; an item that
    /// has no such variant is left out.
    /// </summary>
    public string? VariantSlug { get; init; }

    /// <summary>Leaves out the sealed products of a card game, such as booster boxes.</summary>
    public bool WithoutSealedProducts { get; init; }

    /// <summary>Only the item with the highest price of every category, among those within the price limits.</summary>
    public bool OnlyDearestOfCategory { get; init; }

    /// <summary>Only items that had a closing price in these days, the first and the last included, and that have a price now.</summary>
    public (DateOnly From, DateOnly Until)? PricedBetween { get; init; }

    /// <summary>Only the items with these slugs; empty for all.</summary>
    public IReadOnlyList<string> ItemSlugs { get; init; } = [];

    /// <summary>The days of daily closes each item brings with it, today included.</summary>
    public int HistoryDays { get; init; } = 30;

    /// <summary>Whether the filter is one of the site's own and not typed by a visitor, so that its lists may be cached.</summary>
    public bool IsFixed { get; init; }
}
