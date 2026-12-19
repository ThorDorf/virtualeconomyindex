using VirtualEconomyIndex.Web.Features.PublicData.ChartSeries;

namespace VirtualEconomyIndex.Web.Tests.Features.PublicData.ChartSeries;

public sealed class ChartSeriesWindowTests
{
    [Theory]
    [InlineData(null, 90)]
    [InlineData("7-days", 7)]
    [InlineData("30-days", 30)]
    [InlineData("90-days", 90)]
    public void The_free_ranges_and_the_default_resolve_to_their_days(string? value, int expectedDays)
    {
        Assert.True(ChartSeriesRange.TryGetDays(value, out var days));
        Assert.Equal(expectedDays, days);
    }

    [Theory]
    [InlineData("1-year")]
    [InlineData("all")]
    [InlineData("")]
    [InlineData("7-DAYS")]
    [InlineData("14-days")]
    public void Every_other_value_is_rejected(string value)
    {
        Assert.False(ChartSeriesRange.TryGetDays(value, out _));
    }

    [Fact]
    public void Clip_drops_points_older_than_the_first_day_and_sorts_oldest_first()
    {
        var window = ChartSeriesWindow.Create(new DateTime(2026, 12, 19, 10, 30, 0, DateTimeKind.Utc), 7);

        var clipped = window.Clip(
        [
            new ChartSeriesPoint(new DateOnly(2026, 12, 18), 3m),
            new ChartSeriesPoint(new DateOnly(2026, 12, 11), 2m),
            new ChartSeriesPoint(new DateOnly(2026, 12, 12), 1m),
        ]);

        Assert.Equal(new DateOnly(2026, 12, 12), window.FirstDay);
        Assert.Equal(new DateTime(2026, 12, 12, 0, 0, 0, DateTimeKind.Utc), window.FromUtc);
        Assert.Equal([new DateOnly(2026, 12, 12), new DateOnly(2026, 12, 18)], clipped.Select(point => point.Time));
    }
}
