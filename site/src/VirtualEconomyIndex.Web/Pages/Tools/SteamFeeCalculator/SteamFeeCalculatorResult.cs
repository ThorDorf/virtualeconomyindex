using VirtualEconomyIndex.Domain.Calculators.SteamMarketFee;

namespace VirtualEconomyIndex.Web.Pages.Tools.SteamFeeCalculator;

/// <param name="PerItem">The split for one item.</param>
/// <param name="Total">The split for all items.</param>
/// <param name="Quantity">The number of items.</param>
/// <param name="UnreachableBuyerPriceCents">The entered buyer price when Steam cannot charge exactly that, otherwise null.</param>
public sealed record SteamFeeCalculatorResult(
    SteamMarketFeeBreakdown PerItem,
    SteamMarketFeeBreakdown Total,
    int Quantity,
    long? UnreachableBuyerPriceCents);
