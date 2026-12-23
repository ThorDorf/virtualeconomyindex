using System.Globalization;
using VirtualEconomyIndex.Web.Components.ChartRendering;
using VirtualEconomyIndex.Web.Components.Formatting;
using VirtualEconomyIndex.Web.Tests.Components.Formatting;
using ChartRenderingResult = VirtualEconomyIndex.Web.Components.ChartRendering.ChartRendering;

namespace VirtualEconomyIndex.Web.Tests.Components.ChartRendering;

public sealed class SvgChartRendererTests
{
    private const string FivePointLine = "M0.0,225.0L250.0,150.0L500.0,187.5L750.0,37.5L1000.0,75.0";

    private readonly IDisplayFormatter formatter = DisplayFormatterFactory.Create();

    [Fact]
    public void A_five_point_series_has_the_exact_line_and_area_paths()
    {
        var rendering = Render(Series(1, "10", "12", "11", "15", "14"));

        var path = Assert.Single(rendering.Paths);
        Assert.Equal(FivePointLine, path.LinePath);
        Assert.Equal(FivePointLine + "L1000.0,300.0L0.0,300.0Z", path.AreaPath);
        Assert.Equal(1, path.Slot);
        Assert.False(rendering.IsEmpty);
        Assert.False(rendering.IsIndexed);
    }

    [Fact]
    public void Value_ticks_are_five_price_labels_from_the_bottom_to_the_top()
    {
        var rendering = Render(Series(1, "10", "12", "11", "15", "14"));

        Assert.Equal(
            new[]
            {
                new ChartTick("$8.00", 100m),
                new ChartTick("$10.00", 75m),
                new ChartTick("$12.00", 50m),
                new ChartTick("$14.00", 25m),
                new ChartTick("$16.00", 0m),
            },
            rendering.ValueTicks);
    }

    [Fact]
    public void Time_ticks_are_five_axis_dates_across_the_span()
    {
        var rendering = Render(Series(1, "10", "12", "11", "15", "14"));

        Assert.Equal(
            new[]
            {
                new ChartTick("1 Dec", 0m),
                new ChartTick("2 Dec", 25m),
                new ChartTick("3 Dec", 50m),
                new ChartTick("4 Dec", 75m),
                new ChartTick("5 Dec", 100m),
            },
            rendering.TimeTicks);
    }

    [Fact]
    public void A_span_longer_than_ninety_days_is_labelled_by_month()
    {
        var points = ChartSeriesFactory.Generated(366, index => 30m + (index % 7), new DateOnly(2026, 1, 1));

        var rendering = Render(new NamedSeries("Skinport", 1, points));

        Assert.Equal(
            new[]
            {
                new ChartTick("Jan 2026", 0m),
                new ChartTick("Apr 2026", 24.93m),
                new ChartTick("Jul 2026", 50.14m),
                new ChartTick("Oct 2026", 75.07m),
                new ChartTick("Jan 2027", 100m),
            },
            rendering.TimeTicks);
    }

    [Fact]
    public void A_span_of_one_day_repeats_no_time_label()
    {
        var rendering = Render(Series(1, "10", "11"));

        Assert.Equal("1 Dec; 2 Dec", Labels(rendering.TimeTicks));
    }

    [Fact]
    public void The_last_value_marker_sits_at_the_final_point()
    {
        var rendering = Render(Series(1, "10", "12", "11", "15", "14"));

        Assert.Equal(new ChartLastValue("$14.00", 100m, 25m), rendering.LastValue);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    public void Fewer_than_two_points_give_an_empty_rendering_without_a_path(int pointCount)
    {
        var points = ChartSeriesFactory.Generated(pointCount, index => 10m);

        var rendering = Render(new NamedSeries("Skinport", 1, points));

        Assert.True(rendering.IsEmpty);
        Assert.Empty(rendering.Paths);
        Assert.Empty(rendering.ValueTicks);
        Assert.Empty(rendering.TimeTicks);
        Assert.Null(rendering.LastValue);
    }

    [Fact]
    public void No_series_gives_an_empty_rendering()
    {
        Assert.True(SvgChartRenderer.Render([], ChartUnit.Currency, formatter).IsEmpty);
    }

    [Fact]
    public void A_series_with_fewer_than_two_points_is_left_out_of_a_comparison()
    {
        var rendering = Render(Series(1, "10", "12"), Series(2, "11"));

        var path = Assert.Single(rendering.Paths);
        Assert.Equal(1, path.Slot);
    }

    [Fact]
    public void Missing_days_are_drawn_with_the_carried_forward_close()
    {
        var first = ChartSeriesFactory.FirstDate;
        var points = new[] { new ChartPoint(first, 10m), new ChartPoint(first.AddDays(4), 14m) };

        var rendering = Render(new NamedSeries("Skinport", 1, points));

        var line = Assert.Single(rendering.Paths).LinePath;
        Assert.Equal(4, line.Count(character => character == 'L'));
        Assert.StartsWith("M0.0,", line, StringComparison.Ordinal);
        Assert.Contains("L250.0,", line, StringComparison.Ordinal);
    }

    [Fact]
    public void A_thousand_points_are_drawn_as_four_hundred()
    {
        var points = ChartSeriesFactory.Generated(1000, index => 100m + (index % 37), new DateOnly(2024, 1, 1));

        var rendering = Render(new NamedSeries("Skinport", 1, points));

        var line = Assert.Single(rendering.Paths).LinePath;
        Assert.Equal(SvgChartRenderer.MaximumPoints - 1, line.Count(character => character == 'L'));
        Assert.StartsWith("M0.0,", line, StringComparison.Ordinal);
        Assert.Contains("L1000.0,", line, StringComparison.Ordinal);
    }

    [Fact]
    public void Six_series_get_one_line_each_by_slot_and_no_area()
    {
        var slots = new[] { 3, 1, 6, 2, 5, 4 };
        var series = slots.Select(slot => Series(slot, "30", "31", (30 + slot).ToString(CultureInfo.InvariantCulture))).ToArray();

        var rendering = Render(series);

        Assert.Equal(slots, rendering.Paths.Select(path => path.Slot));
        Assert.All(rendering.Paths, path => Assert.Null(path.AreaPath));
        Assert.All(rendering.Paths, path => Assert.StartsWith("M0.0,", path.LinePath, StringComparison.Ordinal));
        Assert.False(rendering.IsIndexed);
        Assert.Equal(5, rendering.ValueTicks.Count);
    }

    [Fact]
    public void A_seventh_series_is_refused()
    {
        var series = Enumerable.Range(1, 7).Select(slot => Series(Math.Min(slot, 6), "1", "2")).ToArray();

        Assert.Throws<ArgumentException>(() => Render(series));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(7)]
    public void A_slot_outside_one_to_six_is_refused(int slot)
    {
        Assert.Throws<ArgumentException>(() => Render(Series(slot, "1", "2")));
    }

    [Fact]
    public void Two_series_in_one_slot_are_refused()
    {
        Assert.Throws<ArgumentException>(() => Render(Series(2, "1", "2"), Series(2, "1", "2")));
    }

    [Fact]
    public void Series_of_different_scale_are_indexed_to_one_hundred_at_the_range_start()
    {
        var rendering = Render(Series(1, "10", "12"), Series(2, "100", "90"));

        Assert.True(rendering.IsIndexed);
        Assert.Equal("80.00; 100.00; 120.00; 140.00; 160.00", Labels(rendering.ValueTicks));
        Assert.Equal("M0.0,225.0L1000.0,150.0", rendering.Paths[0].LinePath);
        Assert.Equal("M0.0,225.0L1000.0,262.5", rendering.Paths[1].LinePath);
        Assert.Equal(new ChartLastValue("120.00", 100m, 50m), rendering.LastValue);
    }

    [Fact]
    public void Series_of_the_same_scale_share_the_price_axis()
    {
        var rendering = Render(Series(1, "10", "12"), Series(2, "11", "12"));

        Assert.False(rendering.IsIndexed);
        Assert.All(rendering.ValueTicks, tick => Assert.StartsWith("$", tick.Label, StringComparison.Ordinal));
    }

    [Fact]
    public void Prices_at_the_lowest_cent_get_distinct_labels()
    {
        var rendering = Render(Series(1, "0.03", "0.04", "0.03", "0.04"));

        Assert.Equal("$0.02; $0.03; $0.04; $0.05; $0.06", Labels(rendering.ValueTicks));
    }

    [Theory]
    [InlineData("0.002", "0.009")]
    [InlineData("0.0041", "0.0044")]
    [InlineData("0.006", "0.012")]
    public void Prices_below_a_cent_get_distinct_labels_that_are_not_zero(string lowest, string highest)
    {
        var labels = Render(Series(1, lowest, highest, lowest)).ValueTicks.Select(tick => tick.Label).ToList();

        Assert.True(labels.Count >= 2);
        Assert.Equal(labels.Distinct(), labels);

        // Only the bottom of an axis that starts at zero is zero.
        Assert.DoesNotContain("$0.00", labels.Skip(1));
    }

    [Fact]
    public void Index_points_and_percentages_are_labelled_by_their_unit()
    {
        var indexRendering = SvgChartRenderer.Render([Series(1, "1000", "1042.37")], ChartUnit.IndexPoints, formatter);
        var percentRendering = SvgChartRenderer.Render([Series(1, "10", "20")], ChartUnit.Percent, formatter);

        Assert.Equal("980.00; 1,000.00; 1,020.00; 1,040.00; 1,060.00", Labels(indexRendering.ValueTicks));
        Assert.Equal("1,042.37", indexRendering.LastValue?.Label);
        Assert.Equal("5.0%; 10.0%; 15.0%; 20.0%; 25.0%", Labels(percentRendering.ValueTicks));
    }

    [Fact]
    public void Output_does_not_depend_on_the_current_culture()
    {
        var invariant = Render(Series(1, "10", "12", "11", "15", "14"));
        var originalCulture = CultureInfo.CurrentCulture;
        var originalInterfaceCulture = CultureInfo.CurrentUICulture;
        ChartRenderingResult german;
        try
        {
            CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("de-DE");
            CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo("de-DE");
            german = Render(Series(1, "10", "12", "11", "15", "14"));
        }
        finally
        {
            CultureInfo.CurrentCulture = originalCulture;
            CultureInfo.CurrentUICulture = originalInterfaceCulture;
        }

        Assert.Equal(FivePointLine, german.Paths[0].LinePath);
        Assert.Equal(invariant.Paths, german.Paths);
        Assert.Equal(invariant.ValueTicks, german.ValueTicks);
        Assert.Equal(invariant.TimeTicks, german.TimeTicks);
        Assert.Equal(invariant.LastValue, german.LastValue);
    }

    private ChartRenderingResult Render(params NamedSeries[] series) =>
        SvgChartRenderer.Render(series, ChartUnit.Currency, formatter);

    private static string Labels(IEnumerable<ChartTick> ticks) => string.Join("; ", ticks.Select(tick => tick.Label));

    private static NamedSeries Series(int slot, params string[] values) =>
        new("Marketplace " + slot.ToString(CultureInfo.InvariantCulture), slot, ChartSeriesFactory.Daily(values));
}
