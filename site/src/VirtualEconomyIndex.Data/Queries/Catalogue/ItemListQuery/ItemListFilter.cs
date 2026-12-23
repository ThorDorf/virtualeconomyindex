namespace VirtualEconomyIndex.Data.Queries.Catalogue;

/// <summary>
/// The filters a list offers: rarity and price range. Exterior, StatTrak and collection filters are not offered because
/// they would need JSON (data model section 0). The prices are reference prices of the default variant.
/// <c>OnlyWeeklyGainers</c> keeps the items on the calculated list of gainers over 7 days, which leaves out what is rarely traded.
/// </summary>
public sealed record ItemListFilter(string? RarityKey, decimal? MinimumPrice, decimal? MaximumPrice, bool OnlyWeeklyGainers = false);
