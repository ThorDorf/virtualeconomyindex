namespace VirtualEconomyIndex.Domain.Calculators.SteamMarketFee;

/// <summary>
/// The exact Steam Community Market fee rule in integer cents, in both directions (product specification section 5.1).
/// Each fee is rounded down but is never below one cent. Never a flat percentage.
/// </summary>
public static class SteamMarketFeeCalculator
{
    /// <summary>The lowest quantity accepted by <see cref="Multiply"/>.</summary>
    public const int MinimumQuantity = 1;

    /// <summary>The highest quantity accepted by <see cref="Multiply"/>.</summary>
    public const int MaximumQuantity = 1_000;

    /// <summary>The fees and the buyer's payment for a seller who receives <paramref name="sellerReceivesCents"/> (at least 1).</summary>
    public static SteamMarketFeeBreakdown FromSellerProceeds(long sellerReceivesCents, SteamMarketFeeRates rates)
    {
        ArgumentNullException.ThrowIfNull(rates);
        ArgumentOutOfRangeException.ThrowIfLessThan(sellerReceivesCents, 1L);

        long steamFeeCents = FeeCents(sellerReceivesCents, rates.SteamFeePercent);
        long publisherFeeCents = FeeCents(sellerReceivesCents, rates.PublisherFeePercent);

        return new SteamMarketFeeBreakdown(
            sellerReceivesCents,
            steamFeeCents,
            publisherFeeCents,
            sellerReceivesCents + steamFeeCents + publisherFeeCents);
    }

    /// <summary>The lowest price a buyer can pay: the price when the seller receives one cent.</summary>
    public static long MinimumBuyerPriceCents(SteamMarketFeeRates rates)
    {
        return FromSellerProceeds(1, rates).BuyerPaysCents;
    }

    /// <summary>
    /// The split for a buyer price: the largest seller proceeds whose buyer payment does not exceed the price.
    /// The returned <see cref="SteamMarketFeeBreakdown.BuyerPaysCents"/> is the actual buyer price and may be below the argument.
    /// </summary>
    public static SteamMarketFeeBreakdown FromBuyerPrice(long buyerPriceCents, SteamMarketFeeRates rates)
    {
        ArgumentNullException.ThrowIfNull(rates);
        ArgumentOutOfRangeException.ThrowIfLessThan(buyerPriceCents, MinimumBuyerPriceCents(rates));

        decimal divisor = 1m + ((rates.SteamFeePercent + rates.PublisherFeePercent) / 100m);
        long sellerReceivesCents = (long)decimal.Floor(buyerPriceCents / divisor) + 2;

        // The start is at most two above the answer; the loop ends at r = 1 at the latest, because the price is at least the minimum.
        SteamMarketFeeBreakdown breakdown = FromSellerProceeds(Math.Max(sellerReceivesCents, 1), rates);
        while (breakdown.BuyerPaysCents > buyerPriceCents)
        {
            sellerReceivesCents--;
            breakdown = FromSellerProceeds(sellerReceivesCents, rates);
        }

        return breakdown;
    }

    /// <summary>Every amount of <paramref name="breakdownForOne"/> times <paramref name="quantity"/> (1 to 1,000).</summary>
    public static SteamMarketFeeBreakdown Multiply(SteamMarketFeeBreakdown breakdownForOne, int quantity)
    {
        ArgumentNullException.ThrowIfNull(breakdownForOne);
        ArgumentOutOfRangeException.ThrowIfLessThan(quantity, MinimumQuantity);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(quantity, MaximumQuantity);

        return new SteamMarketFeeBreakdown(
            breakdownForOne.SellerReceivesCents * quantity,
            breakdownForOne.SteamFeeCents * quantity,
            breakdownForOne.PublisherFeeCents * quantity,
            breakdownForOne.BuyerPaysCents * quantity);
    }

    private static long FeeCents(long sellerReceivesCents, decimal feePercent)
    {
        long flooredCents = (long)decimal.Floor(sellerReceivesCents * feePercent / 100m);
        return Math.Max(1L, flooredCents);
    }
}
