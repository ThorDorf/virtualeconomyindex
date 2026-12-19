using VirtualEconomyIndex.Web.Components.ChartRendering;

namespace VirtualEconomyIndex.Web.Tests.Components.ChartRendering;

public sealed class LargestTriangleThreeBucketsTests
{
    [Fact]
    public void A_thousand_points_are_reduced_to_four_hundred_keeping_the_first_and_the_last()
    {
        var points = ChartSeriesFactory.Generated(1000, index => 100m + (index % 37) - (index % 11));

        var sampled = LargestTriangleThreeBuckets.Downsample(points, 400);

        Assert.Equal(400, sampled.Count);
        Assert.Equal(points[0], sampled[0]);
        Assert.Equal(points[^1], sampled[^1]);
        for (var index = 1; index < sampled.Count; index++)
        {
            Assert.True(sampled[index].Date > sampled[index - 1].Date);
        }

        Assert.All(sampled, point => Assert.Contains(point, points));
    }

    [Fact]
    public void A_single_spike_is_kept()
    {
        var points = ChartSeriesFactory.Generated(1000, index => index == 517 ? 500m : 100m);

        var sampled = LargestTriangleThreeBuckets.Downsample(points, 400);

        Assert.Contains(points[517], sampled);
    }

    [Fact]
    public void A_short_series_is_returned_unchanged()
    {
        var points = ChartSeriesFactory.Generated(400, index => index);

        Assert.Same(points, LargestTriangleThreeBuckets.Downsample(points, 400));
    }

    [Fact]
    public void A_threshold_below_three_is_refused()
    {
        var points = ChartSeriesFactory.Generated(10, index => index);

        Assert.Throws<ArgumentOutOfRangeException>(() => LargestTriangleThreeBuckets.Downsample(points, 2));
    }
}
