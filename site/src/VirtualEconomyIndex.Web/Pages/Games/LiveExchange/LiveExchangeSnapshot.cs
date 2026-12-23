namespace VirtualEconomyIndex.Web.Pages.Games.LiveExchange;

/// <summary>What was traded in five minutes.</summary>
/// <param name="StartUtc">Their first second.</param>
/// <param name="CoinCount">The coins spent on all items, those without a picture here included.</param>
/// <param name="Sales">The items on which the most coins were spent, most first.</param>
public sealed record LiveExchangeSnapshot(DateTime StartUtc, decimal CoinCount, IReadOnlyList<LiveExchangeSale> Sales);

/// <summary>An item, its average price and how many changed hands.</summary>
public sealed record LiveExchangeSale(string Name, string ImageSourceUrl, string PagePath, decimal Price, decimal Count);
