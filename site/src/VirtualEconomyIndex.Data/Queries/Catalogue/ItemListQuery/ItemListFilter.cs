namespace VirtualEconomyIndex.Data.Queries.Catalogue;

/// <summary>
/// The filters a list offers: rarity and price range. Exterior, StatTrak and collection filters are not offered because
/// they would need JSON (data model section 0). The prices are reference prices of the default variant.
/// The three name filters read what the names say, as in <c>Sticker | Fnatic (Foil) | Cologne 2014</c>, because the
/// catalogue has no column for it. They ignore case, because the game itself writes a team in more than one way.
/// </summary>
/// <param name="RarityKey">The rarity of the item.</param>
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
    bool OnlyWeeklyGainers = false);
