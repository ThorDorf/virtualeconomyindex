using VirtualEconomyIndex.Domain.Calculators.MarketplaceProfit;
using VirtualEconomyIndex.Domain.Calculators.Shared;
using VirtualEconomyIndex.Domain.Calculators.SteamMarketFee;

namespace VirtualEconomyIndex.Domain.Fees;

/// <summary>
/// The total a buyer pays and what a seller receives for one listed price on one marketplace, in cents
/// (decision PROD-1, product specification section 5.3). Deposit and withdrawal fees are not included.
/// </summary>
public static class SellerProceedsCalculator
{
    /// <summary>
    /// The listed price plus the marketplace's buyer fee, or <c>null</c> when that fee is not known. A
    /// <see cref="MarketplaceFeeModel.SteamExact"/> price already is the total.
    /// </summary>
    /// <exception cref="ArgumentOutOfRangeException">The listed price is negative.</exception>
    public static long? TotalBuyerPriceCents(long listedPriceCents, MarketplaceFeeSchedule schedule)
    {
        ArgumentNullException.ThrowIfNull(schedule);
        ArgumentOutOfRangeException.ThrowIfNegative(listedPriceCents);

        return schedule.FeeModel switch
        {
            MarketplaceFeeModel.Percentage => schedule.BuyerFeePercent is { } buyerFeePercent
                ? listedPriceCents + CentRounding.PercentOf(listedPriceCents, buyerFeePercent)
                : null,
            MarketplaceFeeModel.SteamExact => listedPriceCents,
            _ => throw new ArgumentOutOfRangeException(nameof(schedule), schedule.FeeModel, "The fee model is not supported."),
        };
    }

    /// <summary>
    /// What the seller receives for the listed price, or <c>null</c> when the seller fee is not known or a
    /// <see cref="MarketplaceFeeModel.SteamExact"/> price is below the lowest price Steam accepts.
    /// </summary>
    /// <exception cref="ArgumentOutOfRangeException">The listed price is negative.</exception>
    public static long? SellerProceedsCents(long listedPriceCents, MarketplaceFeeSchedule schedule, SteamMarketFeeRates steamRates)
    {
        ArgumentNullException.ThrowIfNull(schedule);
        ArgumentNullException.ThrowIfNull(steamRates);
        ArgumentOutOfRangeException.ThrowIfNegative(listedPriceCents);

        switch (schedule.FeeModel)
        {
            case MarketplaceFeeModel.Percentage:
                return schedule.SellerFeePercent is { } sellerFeePercent
                    ? listedPriceCents - CentRounding.PercentOf(listedPriceCents, sellerFeePercent)
                    : null;
            case MarketplaceFeeModel.SteamExact:
                if (listedPriceCents < SteamMarketFeeCalculator.MinimumBuyerPriceCents(steamRates))
                {
                    return null;
                }

                return SteamMarketFeeCalculator.FromBuyerPrice(listedPriceCents, steamRates).SellerReceivesCents;
            default:
                throw new ArgumentOutOfRangeException(nameof(schedule), schedule.FeeModel, "The fee model is not supported.");
        }
    }
}
