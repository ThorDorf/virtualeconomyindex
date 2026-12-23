namespace VirtualEconomyIndex.Ingestion.Connectors.AlbionOnlineData;

/// <summary>The offers of one item in one city, as a player last saw them.</summary>
/// <param name="ItemIdentifier">The identifier of the game with the enchantment, for example "T4_BAG@2".</param>
/// <param name="City">The city as the source spells it.</param>
/// <param name="LowestSellPrice">The lowest sell order.</param>
/// <param name="SellPriceSeenAtUtc">When a player saw it.</param>
/// <param name="HighestBuyPrice">The highest buy order, or null.</param>
/// <param name="BuyPriceSeenAtUtc">When a player saw that, or null.</param>
public sealed record AlbionOnlinePrice(
    string ItemIdentifier,
    string City,
    decimal LowestSellPrice,
    DateTime SellPriceSeenAtUtc,
    decimal? HighestBuyPrice,
    DateTime? BuyPriceSeenAtUtc);
