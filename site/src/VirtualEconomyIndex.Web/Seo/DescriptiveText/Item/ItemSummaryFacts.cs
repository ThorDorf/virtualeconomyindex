namespace VirtualEconomyIndex.Web.Seo.DescriptiveText.Item;

/// <summary>
/// The numbers and names the data summary of an item or variant page is built from (playbook section 3.4). A variant
/// page passes the variant's own numbers and <see cref="ItemName"/> in the form <c>{Item} ({Variant})</c>. A number
/// that does not exist is <see langword="null"/>; a family whose sentence needs it does not apply.
/// </summary>
/// <param name="ItemName">The display name of the item, or of the item and variant.</param>
/// <param name="WeaponName">The weapon the skin belongs to.</param>
/// <param name="CurrentPrice">The current price in United States dollars.</param>
/// <param name="PriceThirtyDaysAgo">The price 30 days ago in United States dollars.</param>
/// <param name="ThirtyDayChangePercent">The signed change over 30 days; positive is a rise.</param>
/// <param name="MarketplaceCount">The number of marketplaces that list the item.</param>
/// <param name="CheapestMarketplaceName">The marketplace with the lowest price.</param>
/// <param name="LowestPrice">The lowest price across marketplaces.</param>
/// <param name="DearestMarketplaceName">The marketplace with the highest price.</param>
/// <param name="HighestPrice">The highest price across marketplaces.</param>
/// <param name="CollectionName">The collection the item belongs to.</param>
/// <param name="RankInCollection">The position by price inside the collection, 1 being the most expensive.</param>
/// <param name="CollectionPricedItemCount">The number of priced items in the collection.</param>
/// <param name="CollectionMedianPrice">The median price of the priced items in the collection.</param>
/// <param name="UnitsSoldSevenDays">The units that changed hands in the past seven days.</param>
/// <param name="VolumeTopPercent">The item's volume position: 5 means the top 5 percent of skins by trading volume.</param>
/// <param name="HistoryDays">The number of days of stored price history.</param>
/// <param name="HistoryLowPrice">The lowest price in the stored history.</param>
/// <param name="HistoryHighPrice">The highest price in the stored history.</param>
public sealed record ItemSummaryFacts(
    string ItemName,
    string WeaponName,
    decimal? CurrentPrice = null,
    decimal? PriceThirtyDaysAgo = null,
    decimal? ThirtyDayChangePercent = null,
    int MarketplaceCount = 0,
    string? CheapestMarketplaceName = null,
    decimal? LowestPrice = null,
    string? DearestMarketplaceName = null,
    decimal? HighestPrice = null,
    string? CollectionName = null,
    int? RankInCollection = null,
    int? CollectionPricedItemCount = null,
    decimal? CollectionMedianPrice = null,
    int? UnitsSoldSevenDays = null,
    decimal? VolumeTopPercent = null,
    int? HistoryDays = null,
    decimal? HistoryLowPrice = null,
    decimal? HistoryHighPrice = null);
