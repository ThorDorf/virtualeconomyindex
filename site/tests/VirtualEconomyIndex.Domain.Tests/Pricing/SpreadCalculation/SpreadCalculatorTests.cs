using VirtualEconomyIndex.Domain.Pricing;

namespace VirtualEconomyIndex.Domain.Tests.Pricing;

public sealed class SpreadCalculatorTests
{
    [Fact]
    public void Calculate_ask_30_85_and_bid_29_50_gives_1_35_and_4_3760_percent()
    {
        SpreadResult? result = SpreadCalculator.Calculate(30.85m, 29.50m);

        Assert.NotNull(result);
        Assert.Equal(1.35m, result.Amount);
        Assert.Equal(4.3760m, result.Percent);
        Assert.False(result.IsCrossedMarket);
    }

    [Fact]
    public void Calculate_ask_31_20_and_bid_29_50_gives_1_70_and_5_4487_percent()
    {
        SpreadResult? result = SpreadCalculator.Calculate(31.20m, 29.50m);

        Assert.NotNull(result);
        Assert.Equal(1.70m, result.Amount);
        Assert.Equal(5.4487m, result.Percent);
        Assert.False(result.IsCrossedMarket);
    }

    [Fact]
    public void Calculate_bid_above_ask_gives_negative_crossed_market_kept_as_it_is()
    {
        SpreadResult? result = SpreadCalculator.Calculate(30.00m, 30.60m);

        Assert.NotNull(result);
        Assert.Equal(-0.60m, result.Amount);
        Assert.Equal(-2.0000m, result.Percent);
        Assert.True(result.IsCrossedMarket);
    }

    [Fact]
    public void Calculate_without_a_bid_is_null() =>
        Assert.Null(SpreadCalculator.Calculate(30.85m, null));

    [Fact]
    public void Calculate_without_an_ask_is_null() =>
        Assert.Null(SpreadCalculator.Calculate(null, 29.50m));

    [Fact]
    public void Calculate_with_an_ask_not_above_zero_is_null()
    {
        Assert.Null(SpreadCalculator.Calculate(0m, 29.50m));
        Assert.Null(SpreadCalculator.Calculate(-1m, 29.50m));
    }

    [Fact]
    public void HighestBid_of_null_29_50_and_28_00_is_29_50()
    {
        decimal? result = SpreadCalculator.HighestBid(new decimal?[] { null, 29.50m, 28.00m });

        Assert.Equal(29.50m, result);
    }

    [Fact]
    public void HighestBid_ignores_zero_and_negative_values()
    {
        Assert.Equal(12.00m, SpreadCalculator.HighestBid(new decimal?[] { 0m, -3m, 12.00m }));
    }

    [Fact]
    public void HighestBid_is_null_when_no_value_is_above_zero()
    {
        Assert.Null(SpreadCalculator.HighestBid(new decimal?[] { null, 0m }));
        Assert.Null(SpreadCalculator.HighestBid(Array.Empty<decimal?>()));
    }
}
