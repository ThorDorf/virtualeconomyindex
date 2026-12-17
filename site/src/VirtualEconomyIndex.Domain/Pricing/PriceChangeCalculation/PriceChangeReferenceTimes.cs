namespace VirtualEconomyIndex.Domain.Pricing;

/// <summary>The earlier points in time that the price change percentages compare against.</summary>
/// <param name="HourlyBucket24HoursAgoUtc">Start of the hour that lies 24 hours before the current time.</param>
/// <param name="DailyClose7DaysAgo">Date of the daily close seven days before the current date.</param>
/// <param name="DailyClose30DaysAgo">Date of the daily close thirty days before the current date.</param>
public sealed record PriceChangeReferenceTimes(DateTime HourlyBucket24HoursAgoUtc, DateOnly DailyClose7DaysAgo, DateOnly DailyClose30DaysAgo)
{
    /// <summary>Computes the reference times for <paramref name="nowUtc"/>, which must be a Coordinated Universal Time value.</summary>
    public static PriceChangeReferenceTimes For(DateTime nowUtc)
    {
        DateTime hourStartUtc = nowUtc.AddTicks(-(nowUtc.Ticks % TimeSpan.TicksPerHour));
        DateOnly today = DateOnly.FromDateTime(nowUtc);

        return new PriceChangeReferenceTimes(
            hourStartUtc.AddHours(-24),
            today.AddDays(-7),
            today.AddDays(-30));
    }
}
