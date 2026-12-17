using VirtualEconomyIndex.Domain.Pricing;

namespace VirtualEconomyIndex.Domain.Tests.Pricing;

public sealed class PercentageChangeTests
{
    [Fact]
    public void Between_gives_the_percent_change() =>
        Assert.Equal(10.0000m, PercentageChange.Between(110m, 100m)!.Value.Percent);

    [Fact]
    public void Between_rounds_to_four_decimals() =>
        Assert.Equal(0.7962m, PercentageChange.Between(31.65m, 31.40m)!.Value.Percent);

    [Fact]
    public void Between_gives_a_negative_change() =>
        Assert.Equal(-4.0909m, PercentageChange.Between(21.1m, 22m)!.Value.Percent);

    [Theory]
    [InlineData(100, null)]
    [InlineData(null, 100)]
    [InlineData(null, null)]
    [InlineData(100, 0)]
    [InlineData(100, -5)]
    public void Between_returns_null_when_a_value_is_missing_or_the_earlier_value_is_not_positive(int? current, int? earlier) =>
        Assert.Null(PercentageChange.Between(current, earlier));

    [Theory]
    [InlineData(4.1, ChangeDirection.Up)]
    [InlineData(0.049, ChangeDirection.Unchanged)]
    [InlineData(0.05, ChangeDirection.Up)]
    [InlineData(0.0, ChangeDirection.Unchanged)]
    [InlineData(-0.049, ChangeDirection.Unchanged)]
    [InlineData(-0.05, ChangeDirection.Down)]
    [InlineData(-2.3, ChangeDirection.Down)]
    public void Direction_is_unchanged_when_the_percent_rounded_to_one_decimal_is_zero(double percent, ChangeDirection expected) =>
        Assert.Equal(expected, new PercentageChange((decimal)percent).Direction);
}
