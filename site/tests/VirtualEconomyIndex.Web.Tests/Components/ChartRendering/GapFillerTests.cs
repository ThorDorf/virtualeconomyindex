using VirtualEconomyIndex.Web.Components.ChartRendering;

namespace VirtualEconomyIndex.Web.Tests.Components.ChartRendering;

public sealed class GapFillerTests
{
    [Fact]
    public void Missing_days_carry_the_previous_close_forward_and_are_marked()
    {
        var first = new DateOnly(2026, 12, 1);
        var points = new[]
        {
            new ChartPoint(first, 10m),
            new ChartPoint(first.AddDays(3), 13m),
            new ChartPoint(first.AddDays(4), 14m),
        };

        var filled = GapFiller.Fill(points);

        Assert.Equal(
            new[]
            {
                new ChartPoint(first, 10m),
                new ChartPoint(first.AddDays(1), 10m, CarriedForward: true),
                new ChartPoint(first.AddDays(2), 10m, CarriedForward: true),
                new ChartPoint(first.AddDays(3), 13m),
                new ChartPoint(first.AddDays(4), 14m),
            },
            filled);
    }

    [Fact]
    public void Points_are_put_in_date_order()
    {
        var first = new DateOnly(2026, 12, 1);
        var points = new[] { new ChartPoint(first.AddDays(1), 11m), new ChartPoint(first, 10m) };

        var filled = GapFiller.Fill(points);

        Assert.Equal(new[] { first, first.AddDays(1) }, filled.Select(point => point.Date));
        Assert.DoesNotContain(filled, point => point.CarriedForward);
    }

    [Fact]
    public void A_series_without_gaps_is_unchanged()
    {
        var points = ChartSeriesFactory.Daily("1", "2", "3");

        Assert.Equal(points, GapFiller.Fill(points));
    }

    [Fact]
    public void An_empty_series_stays_empty()
    {
        Assert.Empty(GapFiller.Fill([]));
    }

    [Fact]
    public void Two_points_on_one_date_are_refused()
    {
        var date = new DateOnly(2026, 12, 1);

        Assert.Throws<ArgumentException>(() => GapFiller.Fill([new ChartPoint(date, 1m), new ChartPoint(date, 2m)]));
    }
}
