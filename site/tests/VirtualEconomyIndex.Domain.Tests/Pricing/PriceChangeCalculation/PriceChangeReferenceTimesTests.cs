using VirtualEconomyIndex.Domain.Pricing;

namespace VirtualEconomyIndex.Domain.Tests.Pricing.PriceChangeCalculation;

public sealed class PriceChangeReferenceTimesTests
{
    [Fact]
    public void For_gives_the_hour_start_24_hours_earlier_and_the_dates_7_and_30_days_earlier()
    {
        PriceChangeReferenceTimes times = PriceChangeReferenceTimes.For(new DateTime(2027, 1, 1, 12, 34, 0, DateTimeKind.Utc));

        Assert.Equal(new DateTime(2026, 12, 31, 12, 0, 0, DateTimeKind.Utc), times.HourlyBucket24HoursAgoUtc);
        Assert.Equal(new DateOnly(2026, 12, 25), times.DailyClose7DaysAgo);
        Assert.Equal(new DateOnly(2026, 12, 2), times.DailyClose30DaysAgo);
    }
}
