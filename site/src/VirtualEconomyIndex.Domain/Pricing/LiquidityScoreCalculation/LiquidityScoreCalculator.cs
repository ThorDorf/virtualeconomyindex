namespace VirtualEconomyIndex.Domain.Pricing;

/// <summary>Computes the 0 to 100 liquidity score (product specification section 4).</summary>
public static class LiquidityScoreCalculator
{
    /// <summary>Calculates the score. A null volume moves its weight to listings; a null spread (no bid) scores zero for spread.</summary>
    public static int Calculate(
        decimal? averageDailyVolume7Days,
        int listings,
        int eligibleMarketplaces,
        decimal? spreadPercent,
        LiquidityScoreRule rule)
    {
        ArgumentNullException.ThrowIfNull(rule);
        if (averageDailyVolume7Days is < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(averageDailyVolume7Days), "Volume must not be negative.");
        }

        ArgumentOutOfRangeException.ThrowIfNegative(listings);
        ArgumentOutOfRangeException.ThrowIfNegative(eligibleMarketplaces);

        decimal listingsComponent = Saturate(Logarithmic(listings, rule.ListingsSaturation));
        decimal marketplacesComponent = Math.Min(1m, (decimal)eligibleMarketplaces / rule.MarketplacesSaturation);
        decimal spreadComponent = 0m;
        if (spreadPercent is not null)
        {
            spreadComponent = 1m - Math.Min(1m, Math.Max(0m, spreadPercent.Value) / rule.SpreadSaturationPercent);
        }

        decimal sum;
        if (averageDailyVolume7Days is null)
        {
            sum = ((rule.ListingsWeight + rule.VolumeWeight) * listingsComponent)
                + (rule.MarketplacesWeight * marketplacesComponent)
                + (rule.SpreadWeight * spreadComponent);
        }
        else
        {
            decimal volumeComponent = Saturate(Logarithmic((double)averageDailyVolume7Days.Value, rule.VolumeSaturation));
            sum = (rule.VolumeWeight * volumeComponent)
                + (rule.ListingsWeight * listingsComponent)
                + (rule.MarketplacesWeight * marketplacesComponent)
                + (rule.SpreadWeight * spreadComponent);
        }

        decimal score = Math.Round(100m * sum, 0, MidpointRounding.AwayFromZero);
        return (int)Math.Clamp(score, 0m, 100m);
    }

    /// <summary>Maps a score to its label: 0 to 24, 25 to 49, 50 to 74, 75 to 100.</summary>
    public static LiquidityLabel GetLabel(int score)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(score);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(score, 100);
        return score switch
        {
            < 25 => LiquidityLabel.VeryLow,
            < 50 => LiquidityLabel.Low,
            < 75 => LiquidityLabel.Medium,
            _ => LiquidityLabel.High,
        };
    }

    private static double Logarithmic(double value, int saturation)
    {
        return Math.Log10(1d + value) / Math.Log10(1d + saturation);
    }

    private static decimal Saturate(double ratio)
    {
        return (decimal)Math.Min(1d, ratio);
    }
}
