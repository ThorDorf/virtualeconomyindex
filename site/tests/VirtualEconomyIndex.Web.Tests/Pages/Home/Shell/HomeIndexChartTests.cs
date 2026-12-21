using VirtualEconomyIndex.Data.Queries;
using VirtualEconomyIndex.Web.Pages.Home.Shell;

namespace VirtualEconomyIndex.Web.Tests.Pages.Home.Shell;

public sealed class HomeIndexChartTests
{
    [Fact]
    public void Fewer_than_two_points_give_no_chart()
    {
        Assert.Null(HomeIndexChart.Build([]));
        Assert.Null(HomeIndexChart.Build(Points(1000)));
    }

    [Fact]
    public void The_line_spans_the_width_and_the_padded_height()
    {
        var chart = HomeIndexChart.Build(Points(1000, 1100, 1050))!;

        Assert.Equal("0,294.4 600,25.6 1200,160", chart.LinePoints);
        Assert.Equal("0,320 0,294.4 600,25.6 1200,160 1200,320", chart.AreaPoints);
        Assert.Equal([1100m, 1050m, 1000m], chart.GridLines.Select(line => line.Value).ToList());
        Assert.Equal(["25.6", "160", "294.4"], chart.GridLines.Select(line => line.Y).ToList());
        Assert.Equal(new DateOnly(2026, 12, 1), chart.FirstDate);
        Assert.Equal(new DateOnly(2026, 12, 3), chart.LastDate);
        Assert.True(chart.IsRising);
    }

    [Fact]
    public void A_falling_series_is_not_rising_and_a_flat_one_does_not_divide_by_zero()
    {
        Assert.False(HomeIndexChart.Build(Points(1100, 1000))!.IsRising);
        Assert.Equal("0,160 1200,160", HomeIndexChart.Build(Points(1000, 1000))!.LinePoints);
    }

    [Fact]
    public void The_line_ends_at_the_current_value()
    {
        var chart = HomeIndexChart.Build(Points(1000, 1100), 1050m)!;

        Assert.Equal("0,294.4 600,25.6 1200,160", chart.LinePoints);
        Assert.Equal("160", chart.LastPointY);
        Assert.True(chart.IsRising);
    }

    [Theory]
    [InlineData(1008.62, 1042.37, 1000, 1025, 1050)]
    [InlineData(0.031, 0.074, 0.025, 0.05, 0.075)]
    [InlineData(1, 1999, 0, 1000, 2000)]
    public void The_hairlines_are_round_and_hold_every_value(double lowest, double highest, double bottom, double middle, double top)
    {
        var chart = HomeIndexChart.Build(Points((decimal)lowest, (decimal)highest))!;

        Assert.Equal([(decimal)top, (decimal)middle, (decimal)bottom], chart.GridLines.Select(line => line.Value).ToList());
        Assert.InRange((decimal)highest, chart.GridLines[2].Value, chart.GridLines[0].Value);
    }

    private static List<SparklinePointReadModel> Points(params decimal[] values) =>
        values.Select((value, day) => new SparklinePointReadModel(new DateOnly(2026, 12, 1).AddDays(day), value)).ToList();
}
