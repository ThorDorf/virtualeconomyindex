using VirtualEconomyIndex.Domain.Calculators.MarketplaceProfit;
using VirtualEconomyIndex.Domain.Calculators.Shared;
using VirtualEconomyIndex.Domain.Calculators.TradeUpContract;
using VirtualEconomyIndex.Web.Pages.Tools.Shared;
using VirtualEconomyIndex.Web.Pages.Tools.Shared.MarketplaceFees;

namespace VirtualEconomyIndex.Web.Pages.Tools.TradeUpCalculator;

/// <summary>Where the result of a contract is sold, which decides the fee.</summary>
/// <param name="Key">The value in the address.</param>
/// <param name="Name">The name of the marketplace; null for the Steam market and for no sale.</param>
/// <param name="SellerFeePercent">What the marketplace keeps; null for the Steam market, which has its own way of counting.</param>
public sealed record TradeUpSale(string Key, string? Name, decimal? SellerFeePercent)
{
    public static TradeUpSale Steam { get; } = new("steam", null, null);

    public static TradeUpSale WithoutFee { get; } = new("none", null, 0m);

    /// <summary>The Steam market, every marketplace whose one fee somebody read on its own page, and no fee.</summary>
    public static IReadOnlyList<TradeUpSale> GetAll(IToolMarketplaceFeeProvider fees)
    {
        ArgumentNullException.ThrowIfNull(fees);
        return
        [
            Steam,
            .. fees.GetAll()
                .Where(fee => fee is { IsConfirmed: true, Schedule: { FeeModel: MarketplaceFeeModel.Percentage, SellerFeePercent: not null } })
                .OrderBy(fee => fee.Schedule.SellerFeePercent)
                .Select(fee => new TradeUpSale(fee.Slug, fee.Name, fee.Schedule.SellerFeePercent)),
            WithoutFee,
        ];
    }

    /// <summary>The settings of a contract whose result is sold here.</summary>
    public TradeUpOptions ToOptions(int inputCount, TradeUpCalculatorOptions settings, SteamMarketFeeOptions steamFee)
    {
        ArgumentNullException.ThrowIfNull(settings);
        ArgumentNullException.ThrowIfNull(steamFee);
        return new TradeUpOptions(inputCount, settings.NormaliseInputFloats, SellerFeePercent is null, steamFee.ToRates())
        {
            SellerFeePercent = SellerFeePercent ?? 0m,
            SteamMaximumBuyerPriceCents = CentRounding.RoundHalfUp(steamFee.MaximumBuyerPriceDollars * 100m),
        };
    }
}
