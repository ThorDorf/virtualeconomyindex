namespace VirtualEconomyIndex.Domain.Calculators.SteamMarketFee;

/// <summary>The two Steam Community Market fee rates, in percent of the seller's proceeds (product specification section 5.1).</summary>
/// <param name="SteamFeePercent">Steam's own fee, from 0 to 100.</param>
/// <param name="PublisherFeePercent">The game publisher's fee, from 0 to 100.</param>
public sealed record SteamMarketFeeRates(decimal SteamFeePercent, decimal PublisherFeePercent)
{
    /// <summary>Steam's own fee, from 0 to 100.</summary>
    public decimal SteamFeePercent { get; } = ValidatePercent(SteamFeePercent, nameof(SteamFeePercent));

    /// <summary>The game publisher's fee, from 0 to 100.</summary>
    public decimal PublisherFeePercent { get; } = ValidatePercent(PublisherFeePercent, nameof(PublisherFeePercent));

    /// <summary>The rates in force at the time of writing: 5 percent Steam fee and 10 percent publisher fee.</summary>
    public static SteamMarketFeeRates Default { get; } = new(5m, 10m);

    private static decimal ValidatePercent(decimal percent, string parameterName)
    {
        if (percent < 0m || percent > 100m)
        {
            throw new ArgumentOutOfRangeException(parameterName, percent, "A fee percent must be from 0 to 100.");
        }

        return percent;
    }
}
