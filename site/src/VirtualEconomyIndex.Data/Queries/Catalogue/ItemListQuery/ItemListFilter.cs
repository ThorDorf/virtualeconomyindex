namespace VirtualEconomyIndex.Data.Queries.Catalogue;

/// <summary>
/// The filters a list offers: rarity and price range. Exterior, StatTrak and collection filters are not offered because
/// they would need JSON (data model section 0). The prices are reference prices of the default variant.
/// </summary>
/// <param name="RarityKey">The rarity, or null for all.</param>
/// <param name="MinimumPrice">The lowest price, or null.</param>
/// <param name="MaximumPrice">The highest price, or null.</param>
/// <param name="OnlyWeeklyGainers">Only items on the stored list of 7 day gainers, whose moves passed the filters of the movers.</param>
public sealed record ItemListFilter(string? RarityKey, decimal? MinimumPrice, decimal? MaximumPrice, bool OnlyWeeklyGainers = false);
