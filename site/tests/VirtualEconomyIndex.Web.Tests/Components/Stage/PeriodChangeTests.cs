using VirtualEconomyIndex.Web.Components.ChartRendering;
using VirtualEconomyIndex.Web.Components.Stage;

namespace VirtualEconomyIndex.Web.Tests.Components.Stage;

public sealed class PeriodChangeTests
{
    [Theory]
    [InlineData(7, 7)]
    [InlineData(89, 90)]
    [InlineData(90, 90)]
    [InlineData(12, 12)]
    public void The_change_runs_from_the_first_to_the_last_day(int days, int expectedDays)
    {
        var change = PeriodChange.Over([Point(0, 200m), Point(1, 500m), Point(days, 150m)])!;

        Assert.Equal(-25m, change.Percent);
        Assert.Equal(expectedDays, change.Days);
    }

    [Fact]
    public void No_line_or_a_start_at_zero_has_no_change()
    {
        Assert.Null(PeriodChange.Over(null));
        Assert.Null(PeriodChange.Over([Point(0, 1m)]));
        Assert.Null(PeriodChange.Over([Point(0, 0m), Point(1, 1m)]));
    }

    private static ChartPoint Point(int day, decimal value) => new(new DateOnly(2026, 9, 1).AddDays(day), value);
}
