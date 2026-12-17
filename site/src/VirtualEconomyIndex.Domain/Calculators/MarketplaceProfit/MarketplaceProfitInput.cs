using VirtualEconomyIndex.Domain.Calculators.SteamMarketFee;

namespace VirtualEconomyIndex.Domain.Calculators.MarketplaceProfit;

/// <summary>The inputs of <see cref="MarketplaceProfitCalculator.Calculate"/>.</summary>
/// <param name="BuyPriceCents">Price of one item on the buy marketplace.</param>
/// <param name="SellPriceCents">Price of one item on the sell marketplace.</param>
/// <param name="BuyMarketplace">Fees of the buy marketplace.</param>
/// <param name="SellMarketplace">Fees of the sell marketplace.</param>
/// <param name="IncludeWithdrawal">Whether the withdrawal fee of the sell marketplace is deducted.</param>
/// <param name="Quantity">Number of items, 1 to 1,000.</param>
/// <param name="SteamRates">Steam fee rates, used when either side is <see cref="MarketplaceFeeModel.SteamExact"/>.</param>
public sealed record MarketplaceProfitInput(
    long BuyPriceCents,
    long SellPriceCents,
    MarketplaceFeeSchedule BuyMarketplace,
    MarketplaceFeeSchedule SellMarketplace,
    bool IncludeWithdrawal,
    int Quantity,
    SteamMarketFeeRates SteamRates);
