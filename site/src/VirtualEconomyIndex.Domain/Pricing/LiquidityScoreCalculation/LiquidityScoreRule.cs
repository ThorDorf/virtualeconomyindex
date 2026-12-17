namespace VirtualEconomyIndex.Domain.Pricing;

/// <summary>Weights and saturation points of the liquidity score (product specification section 4).</summary>
public sealed record LiquidityScoreRule(
    decimal VolumeWeight,
    decimal ListingsWeight,
    decimal MarketplacesWeight,
    decimal SpreadWeight,
    int VolumeSaturation,
    int ListingsSaturation,
    int MarketplacesSaturation,
    decimal SpreadSaturationPercent)
{
    /// <summary>The rule of the product specification.</summary>
    public static LiquidityScoreRule Default { get; } = new(0.40m, 0.30m, 0.20m, 0.10m, 100, 500, 8, 30m);
}
