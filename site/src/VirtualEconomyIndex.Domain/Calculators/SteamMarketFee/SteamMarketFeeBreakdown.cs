namespace VirtualEconomyIndex.Domain.Calculators.SteamMarketFee;

/// <summary>The split of one Steam Community Market sale, in cents.</summary>
public sealed record SteamMarketFeeBreakdown(long SellerReceivesCents, long SteamFeeCents, long PublisherFeeCents, long BuyerPaysCents)
{
    /// <summary>The Steam fee and the publisher fee added.</summary>
    public long TotalFeeCents => SteamFeeCents + PublisherFeeCents;

    /// <summary>The share of the buyer's payment that is fee, in percent.</summary>
    public decimal EffectiveFeePercent => TotalFeeCents * 100m / BuyerPaysCents;
}
