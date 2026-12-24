using VirtualEconomyIndex.Domain.Calculators.SteamMarketFee;

namespace VirtualEconomyIndex.Web.Pages.Tools.SteamFeeCalculator;

/// <param name="Split">Who gets what of one sale.</param>
/// <param name="UnreachableBuyerPriceCents">The entered buyer price when Steam cannot charge exactly that, otherwise null.</param>
public sealed record SteamFeeCalculatorResult(SteamMarketFeeBreakdown Split, long? UnreachableBuyerPriceCents);
