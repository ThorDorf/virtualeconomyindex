namespace VirtualEconomyIndex.Web.Pages.Games.LiveExchange;

/// <summary>What was traded in five minutes.</summary>
/// <param name="StartUtc">Their first second.</param>
/// <param name="CoinCount">The coins spent on all items, those without a picture here included.</param>
/// <param name="Sales">The items on which the most coins were spent, most first.</param>
/// <param name="CoinsPerBond">What a bond cost, which the maker of the game sells for real money; null while none was seen.</param>
public sealed record LiveExchangeSnapshot(DateTime StartUtc, decimal CoinCount, IReadOnlyList<LiveExchangeSale> Sales, decimal? CoinsPerBond);

/// <summary>An item, its average price and how many changed hands.</summary>
public sealed record LiveExchangeSale(string Name, string ImageSourceUrl, string PagePath, decimal Price, decimal Count)
{
    /// <summary>The coins that all of them cost together.</summary>
    public decimal Total => Price * Count;
}
