using System.Globalization;
using VirtualEconomyIndex.Web.Components.Formatting;
using VirtualEconomyIndex.Web.Components.SparklineRendering;

namespace VirtualEconomyIndex.Web.Tests.Components.SparklineRendering;

public sealed class SparklineRendererTests
{
    private const string ThirtyPointExpected =
        "2,30 6,17.5 10,24 14,11.5 18,17.9 22,24.4 26,11.9 30,18.4 34,24.8 38,12.3 "
        + "42,18.8 46,25.3 50,12.8 54,19.2 58,6.7 62,13.2 66,19.7 70,7.2 74,13.6 78,20.1 "
        + "82,7.6 86,14.1 90,20.5 94,8 98,14.5 102,2 106,8.5 110,14.9 114,2.4 118,8.9";

    private static List<decimal> ThirtyPointSeries()
        => Enumerable.Range(0, 30).Select(index => 100m + index * 7 % 11 + index / 4m).ToList();

    [Fact]
    public void A_rising_series_is_a_gain_and_runs_from_bottom_left_to_top_right()
    {
        var result = SparklineRenderer.Render([1m, 2m, 3m]);

        Assert.Equal("2,30 60,16 118,2", result.PolylinePoints);
        Assert.Equal(ChangeDirection.Gain, result.Direction);
        Assert.False(result.IsEmpty);
        Assert.Equal(120, result.Width);
        Assert.Equal(32, result.Height);
    }

    [Fact]
    public void A_falling_series_is_a_loss_and_runs_from_top_left_to_bottom_right()
    {
        var result = SparklineRenderer.Render([3m, 2m, 1m]);

        Assert.Equal("2,2 60,16 118,30", result.PolylinePoints);
        Assert.Equal(ChangeDirection.Loss, result.Direction);
    }

    [Fact]
    public void A_flat_series_is_drawn_at_mid_height_and_is_neutral()
    {
        var result = SparklineRenderer.Render([5m, 5m, 5m]);

        Assert.Equal("2,16 60,16 118,16", result.PolylinePoints);
        Assert.Equal(ChangeDirection.Neutral, result.Direction);
    }

    [Fact]
    public void Two_points_are_enough()
    {
        var result = SparklineRenderer.Render([10m, 11m]);

        Assert.Equal("2,30 118,2", result.PolylinePoints);
        Assert.Equal(ChangeDirection.Gain, result.Direction);
        Assert.False(result.IsEmpty);
    }

    [Fact]
    public void One_point_is_empty()
    {
        var result = SparklineRenderer.Render([10m]);

        Assert.True(result.IsEmpty);
        Assert.Equal(string.Empty, result.PolylinePoints);
        Assert.Equal(ChangeDirection.Neutral, result.Direction);
    }

    [Fact]
    public void No_points_is_empty()
    {
        var result = SparklineRenderer.Render([]);

        Assert.True(result.IsEmpty);
        Assert.Equal(string.Empty, result.PolylinePoints);
    }

    [Fact]
    public void A_change_that_rounds_to_zero_is_neutral()
    {
        // +0.04 percent
        Assert.Equal(ChangeDirection.Neutral, SparklineRenderer.Render([10000m, 10004m]).Direction);

        // +0.05 percent rounds away from zero to 0.1
        Assert.Equal(ChangeDirection.Gain, SparklineRenderer.Render([10000m, 10005m]).Direction);
        Assert.Equal(ChangeDirection.Loss, SparklineRenderer.Render([10000m, 9995m]).Direction);
    }

    [Fact]
    public void A_first_point_of_zero_is_neutral()
    {
        var result = SparklineRenderer.Render([0m, 5m, 9m]);

        Assert.Equal(ChangeDirection.Neutral, result.Direction);
        Assert.False(result.IsEmpty);
    }

    [Fact]
    public void A_series_of_thirty_points_has_the_exact_expected_string()
    {
        var result = SparklineRenderer.Render(ThirtyPointSeries());

        Assert.Equal(ThirtyPointExpected, result.PolylinePoints);
        Assert.Equal(ChangeDirection.Gain, result.Direction);
    }

    [Fact]
    public void A_custom_size_changes_the_drawable_area()
    {
        var result = SparklineRenderer.Render([1m, 2m], 60, 20);

        Assert.Equal("2,18 58,2", result.PolylinePoints);
        Assert.Equal(60, result.Width);
        Assert.Equal(20, result.Height);
    }

    [Fact]
    public void The_output_is_identical_under_another_culture()
    {
        CultureInfo original = CultureInfo.CurrentCulture;
        try
        {
            CultureInfo.CurrentCulture = new CultureInfo("da-DK");

            var result = SparklineRenderer.Render(ThirtyPointSeries());

            Assert.Equal(ThirtyPointExpected, result.PolylinePoints);
            Assert.Contains("17.5", result.PolylinePoints);
        }
        finally
        {
            CultureInfo.CurrentCulture = original;
        }
    }

    [Fact]
    public void The_same_input_gives_the_same_output_every_time()
    {
        var series = ThirtyPointSeries();

        Assert.Equal(SparklineRenderer.Render(series), SparklineRenderer.Render(series));
    }
}
