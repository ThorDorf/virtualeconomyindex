namespace VirtualEconomyIndex.Domain.Pricing;

/// <summary>Computes the 24 hour, 7 day and 30 day change of a price against the earlier values.</summary>
public static class PriceChangeCalculator
{
    /// <summary>
    /// Each change is the current price divided by the earlier value, minus one, as a percentage.
    /// No value is interpolated: a missing or non-positive earlier value gives <c>null</c> for that change.
    /// </summary>
    public static PriceChangeSet Calculate(
        decimal? currentPrice,
        decimal? hourlyPrice24HoursAgo,
        decimal? dailyClose7DaysAgo,
        decimal? dailyClose30DaysAgo) =>
        new(
            PercentageChange.Between(currentPrice, hourlyPrice24HoursAgo),
            PercentageChange.Between(currentPrice, dailyClose7DaysAgo),
            PercentageChange.Between(currentPrice, dailyClose30DaysAgo));
}
