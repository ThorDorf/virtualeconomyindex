using System.Globalization;
using VirtualEconomyIndex.Domain.Calculators.FloatRange;

namespace VirtualEconomyIndex.Domain.Tests.Calculators.FloatRange;

public sealed class FloatRangeCalculatorTests
{
    private static decimal Rounded(decimal value) => Math.Round(value, 1, MidpointRounding.AwayFromZero);

    private static decimal Parse(string text) => decimal.Parse(text, CultureInfo.InvariantCulture);

    [Theory]
    [InlineData("0.00", WearBand.FactoryNew)]
    [InlineData("0.0699", WearBand.FactoryNew)]
    [InlineData("0.07", WearBand.MinimalWear)]
    [InlineData("0.1499", WearBand.MinimalWear)]
    [InlineData("0.15", WearBand.FieldTested)]
    [InlineData("0.3799", WearBand.FieldTested)]
    [InlineData("0.38", WearBand.WellWorn)]
    [InlineData("0.4499", WearBand.WellWorn)]
    [InlineData("0.45", WearBand.BattleScarred)]
    [InlineData("1.00", WearBand.BattleScarred)]
    public void GetWearBand_maps_every_boundary(string floatText, WearBand expected)
    {
        Assert.Equal(expected, FloatRangeCalculator.GetWearBand(Parse(floatText)));
    }

    [Theory]
    [InlineData("-0.0001")]
    [InlineData("1.0001")]
    public void GetWearBand_rejects_values_outside_zero_to_one(string floatText)
    {
        decimal floatValue = Parse(floatText);

        Assert.Throws<ArgumentOutOfRangeException>(() => FloatRangeCalculator.GetWearBand(floatValue));
    }

    [Fact]
    public void Worked_example_range_0_10_to_0_70_gives_four_intervals()
    {
        IReadOnlyList<WearBandInterval> intervals = FloatRangeCalculator.GetIntervals(0.10m, 0.70m);

        Assert.Equal(4, intervals.Count);
        Assert.DoesNotContain(intervals, interval => interval.WearBand == WearBand.FactoryNew);

        Assert.Equal(WearBand.MinimalWear, intervals[0].WearBand);
        Assert.Equal(0.10m, intervals[0].LowerFloat);
        Assert.Equal(0.15m, intervals[0].UpperFloat);
        Assert.Equal(8.3m, Rounded(intervals[0].SharePercent));

        Assert.Equal(WearBand.FieldTested, intervals[1].WearBand);
        Assert.Equal(0.15m, intervals[1].LowerFloat);
        Assert.Equal(0.38m, intervals[1].UpperFloat);
        Assert.Equal(38.3m, Rounded(intervals[1].SharePercent));

        Assert.Equal(WearBand.WellWorn, intervals[2].WearBand);
        Assert.Equal(0.38m, intervals[2].LowerFloat);
        Assert.Equal(0.45m, intervals[2].UpperFloat);
        Assert.Equal(11.7m, Rounded(intervals[2].SharePercent));

        Assert.Equal(WearBand.BattleScarred, intervals[3].WearBand);
        Assert.Equal(0.45m, intervals[3].LowerFloat);
        Assert.Equal(0.70m, intervals[3].UpperFloat);
        Assert.Equal(41.7m, Rounded(intervals[3].SharePercent));
    }

    [Fact]
    public void Full_range_gives_shares_7_8_23_7_and_55()
    {
        IReadOnlyList<WearBandInterval> intervals = FloatRangeCalculator.GetIntervals(0.00m, 1.00m);

        Assert.Equal(5, intervals.Count);
        decimal[] expectedShares = [7m, 8m, 23m, 7m, 55m];
        Assert.Equal(expectedShares, intervals.Select(interval => interval.SharePercent).ToArray());
        Assert.Equal(WearBand.FactoryNew, intervals[0].WearBand);
        Assert.Equal(WearBand.BattleScarred, intervals[4].WearBand);
    }

    [Fact]
    public void Factory_New_only_range_gives_one_interval_with_100_percent()
    {
        IReadOnlyList<WearBandInterval> intervals = FloatRangeCalculator.GetIntervals(0.00m, 0.07m);

        WearBandInterval single = Assert.Single(intervals);
        Assert.Equal(WearBand.FactoryNew, single.WearBand);
        Assert.Equal(0.00m, single.LowerFloat);
        Assert.Equal(0.07m, single.UpperFloat);
        Assert.Equal(100m, single.SharePercent);
    }

    [Theory]
    [InlineData("0.00", "1.00")]
    [InlineData("0.10", "0.70")]
    [InlineData("0.00", "0.07")]
    [InlineData("0.149", "0.151")]
    [InlineData("0.37", "0.46")]
    [InlineData("0.2345", "0.8765")]
    public void Shares_always_sum_to_100(string minimumText, string maximumText)
    {
        IReadOnlyList<WearBandInterval> intervals = FloatRangeCalculator.GetIntervals(
            Parse(minimumText),
            Parse(maximumText));

        decimal total = intervals.Sum(interval => interval.SharePercent);

        Assert.True(Math.Abs(100m - total) < 0.000001m, $"Shares summed to {total}.");
    }

    [Theory]
    [InlineData("-0.01", "0.50")]
    [InlineData("0.00", "1.01")]
    [InlineData("0.50", "0.50")]
    [InlineData("0.60", "0.40")]
    public void GetIntervals_rejects_invalid_ranges(string minimumText, string maximumText)
    {
        decimal minimum = Parse(minimumText);
        decimal maximum = Parse(maximumText);

        Assert.ThrowsAny<ArgumentOutOfRangeException>(() => FloatRangeCalculator.GetIntervals(minimum, maximum));
    }

    [Theory]
    [InlineData("0.10", true)]
    [InlineData("0.70", true)]
    [InlineData("0.15", true)]
    [InlineData("0.09", false)]
    [InlineData("0.71", false)]
    public void IsWithinRange_includes_both_ends(string floatText, bool expected)
    {
        Assert.Equal(expected, FloatRangeCalculator.IsWithinRange(Parse(floatText), 0.10m, 0.70m));
    }

    [Fact]
    public void MapToRange_maps_the_raw_float_onto_the_range()
    {
        Assert.Equal(0.096m, FloatRangeCalculator.MapToRange(0.12m, 0.00m, 0.80m));
        Assert.Equal(0.10m, FloatRangeCalculator.MapToRange(0.00m, 0.10m, 0.70m));
        Assert.Equal(0.70m, FloatRangeCalculator.MapToRange(1.00m, 0.10m, 0.70m));
    }

    [Theory]
    [InlineData("1.2", "0.00", "0.80")]
    [InlineData("-0.1", "0.00", "0.80")]
    [InlineData("0.5", "0.80", "0.80")]
    public void MapToRange_rejects_invalid_arguments(string rawText, string minimumText, string maximumText)
    {
        decimal raw = Parse(rawText);
        decimal minimum = Parse(minimumText);
        decimal maximum = Parse(maximumText);

        Assert.ThrowsAny<ArgumentOutOfRangeException>(() => FloatRangeCalculator.MapToRange(raw, minimum, maximum));
    }
}
