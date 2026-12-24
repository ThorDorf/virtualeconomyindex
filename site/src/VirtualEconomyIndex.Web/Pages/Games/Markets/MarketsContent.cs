namespace VirtualEconomyIndex.Web.Pages.Games.Markets;

/// <summary>The price gaps of a game.</summary>
/// <param name="Trades">What can be bought in one place and sold in another with something left after the fee; the largest share first.</param>
/// <param name="Differences">What costs more in one place than in another.</param>
/// <param name="Cheapest">Per marketplace the share of the items that cost least there, in percent.</param>
/// <param name="BuyerFeeUnknown">The marketplaces whose fee for buyers is not confirmed.</param>
/// <param name="SellerFeeKnown">The marketplaces whose fee for sellers is confirmed.</param>
public sealed record MarketsContent(
    IReadOnlyList<MarketGap> Trades,
    IReadOnlyList<MarketGap> Differences,
    IReadOnlyList<(string Name, int Percent)> Cheapest,
    IReadOnlyList<string> BuyerFeeUnknown,
    IReadOnlyList<string> SellerFeeKnown);
