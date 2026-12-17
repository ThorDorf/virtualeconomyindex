using VirtualEconomyIndex.Domain.Pricing;

namespace VirtualEconomyIndex.Domain.Tests.Pricing;

public sealed class LiquidityScoreCalculatorTests
{
    private static readonly LiquidityScoreRule Rule = LiquidityScoreRule.Default;

    [Theory]
    [InlineData(20.0, 165, 4, 5.4487, 69)]
    [InlineData(20.0, 165, 4, 4.3760, 70)]
    [InlineData(null, 165, 4, null, 68)]
    [InlineData(100.0, 500, 8, 0.0, 100)]
    [InlineData(0.0, 0, 0, null, 0)]
    [InlineData(20.0, 165, 4, -2.0, 71)]
    public void Calculate_returns_the_specified_score(double? volume, int listings, int marketplaces, double? spread, int expected)
    {
        int score = LiquidityScoreCalculator.Calculate(ToDecimal(volume), listings, marketplaces, ToDecimal(spread), Rule);

        Assert.Equal(expected, score);
    }

    [Fact]
    public void Calculate_treats_a_spread_above_the_saturation_as_the_saturation()
    {
        int wide = LiquidityScoreCalculator.Calculate(20m, 165, 4, 45m, Rule);
        int saturated = LiquidityScoreCalculator.Calculate(20m, 165, 4, 30m, Rule);

        Assert.Equal(saturated, wide);
    }

    [Fact]
    public void Calculate_clamps_values_above_every_saturation_to_100()
    {
        Assert.Equal(100, LiquidityScoreCalculator.Calculate(100000m, 100000, 50, 0m, Rule));
    }

    [Fact]
    public void Calculate_rejects_negative_arguments()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => LiquidityScoreCalculator.Calculate(-1m, 1, 1, 1m, Rule));
        Assert.Throws<ArgumentOutOfRangeException>(() => LiquidityScoreCalculator.Calculate(1m, -1, 1, 1m, Rule));
        Assert.Throws<ArgumentOutOfRangeException>(() => LiquidityScoreCalculator.Calculate(1m, 1, -1, 1m, Rule));
    }

    [Theory]
    [InlineData(0, LiquidityLabel.VeryLow)]
    [InlineData(24, LiquidityLabel.VeryLow)]
    [InlineData(25, LiquidityLabel.Low)]
    [InlineData(49, LiquidityLabel.Low)]
    [InlineData(50, LiquidityLabel.Medium)]
    [InlineData(74, LiquidityLabel.Medium)]
    [InlineData(75, LiquidityLabel.High)]
    [InlineData(100, LiquidityLabel.High)]
    public void GetLabel_maps_the_score_ranges(int score, LiquidityLabel expected)
    {
        Assert.Equal(expected, LiquidityScoreCalculator.GetLabel(score));
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(101)]
    public void GetLabel_rejects_scores_outside_the_range(int score)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => LiquidityScoreCalculator.GetLabel(score));
    }

    private static decimal? ToDecimal(double? value)
    {
        return value is null ? null : (decimal)value.Value;
    }
}
