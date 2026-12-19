using System.Globalization;
using VirtualEconomyIndex.Web.Components.ChartRendering;

namespace VirtualEconomyIndex.Web.Tests.Components.ChartRendering;

public sealed class NiceScaleTests
{
    private static readonly decimal[] StepMantissas = [1m, 2m, 2.5m, 5m];

    [Theory]
    [InlineData("0.03", "0.05", "0", "0.02,0.03,0.04,0.05,0.06")]
    [InlineData("28.9", "33.1", "0", "28,30,32,34,36")]
    [InlineData("950", "18450", "0", "0,5000,10000,15000,20000")]
    [InlineData("0.030", "0.034", "0", "0.028,0.030,0.032,0.034,0.036")]
    [InlineData("0.030", "0.034", "0.01", "0.02,0.03,0.04,0.05,0.06")]
    [InlineData("-5", "5", "0", "-10,-5,0,5,10")]
    [InlineData("31.2", "31.2", "0", "28,30,32,34,36")]
    [InlineData("0", "0", "0", "0,0.25,0.5,0.75,1")]
    [InlineData("1000", "1042.37", "0.01", "980,1000,1020,1040,1060")]
    public void Ticks_are_nice_and_cover_the_padded_range(string minimum, string maximum, string resolution, string expected)
    {
        var dataMinimum = Parse(minimum);
        var dataMaximum = Parse(maximum);

        var scale = NiceScale.Create(dataMinimum, dataMaximum, Parse(resolution));

        var expectedTicks = expected.Split(',').Select(Parse).ToList();
        Assert.Equal(expectedTicks, scale.Ticks);
        Assert.Contains(StepMantissa(scale.Step), StepMantissas);
        Assert.True(scale.Minimum <= dataMinimum);
        Assert.True(scale.Maximum >= dataMaximum);
    }

    [Fact]
    public void The_data_range_is_padded_by_eight_percent_on_each_side()
    {
        // Unpadded, 10 to 20 fits a step of 2.5 exactly; padded to 9.2 to 20.8 it needs a step of 5.
        var scale = NiceScale.Create(10m, 20m);

        Assert.Equal("5; 10; 15; 20; 25", string.Join("; ", scale.Ticks.Select(tick => tick.ToString(CultureInfo.InvariantCulture))));
    }

    [Fact]
    public void Ticks_are_evenly_spaced_by_the_step()
    {
        var scale = NiceScale.Create(28.9m, 33.1m);

        for (var index = 1; index < scale.Ticks.Count; index++)
        {
            Assert.Equal(scale.Step, scale.Ticks[index] - scale.Ticks[index - 1]);
        }

        Assert.Equal(2m, scale.Step);
        Assert.Equal(28m, scale.Minimum);
        Assert.Equal(36m, scale.Maximum);
    }

    [Fact]
    public void The_scale_is_not_forced_to_zero()
    {
        var scale = NiceScale.Create(1000m, 1042.37m);

        Assert.True(scale.Minimum > 900m);
    }

    [Fact]
    public void Positive_data_never_gets_a_negative_tick()
    {
        var scale = NiceScale.Create(0.5m, 100m);

        Assert.All(scale.Ticks, tick => Assert.True(tick >= 0m));
    }

    [Fact]
    public void A_resolution_keeps_steps_whole_multiples_of_it()
    {
        var scale = NiceScale.Create(0.031m, 0.032m, 0.01m);

        Assert.Equal(0m, scale.Step % 0.01m);
        Assert.Equal(scale.Ticks.Count, scale.Ticks.Distinct().Count());
    }

    [Fact]
    public void A_minimum_above_the_maximum_is_refused()
    {
        Assert.Throws<ArgumentException>(() => NiceScale.Create(2m, 1m));
    }

    private static decimal Parse(string value) => decimal.Parse(value, CultureInfo.InvariantCulture);

    private static decimal StepMantissa(decimal step)
    {
        while (step >= 10m)
        {
            step /= 10m;
        }

        while (step < 1m)
        {
            step *= 10m;
        }

        return step;
    }
}
