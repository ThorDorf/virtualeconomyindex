using System.Globalization;
using VirtualEconomyIndex.Domain.Calculators.Shared;

namespace VirtualEconomyIndex.Domain.Tests.Calculators.Shared;

public sealed class CentRoundingTests
{
    [Theory]
    [InlineData("0.0", 0)]
    [InlineData("0.4", 0)]
    [InlineData("0.5", 1)]
    [InlineData("1.5", 2)]
    [InlineData("2.49", 2)]
    [InlineData("2.5", 3)]
    [InlineData("112.0", 112)]
    public void RoundHalfUp_rounds_midpoints_up(string cents, long expected)
    {
        Assert.Equal(expected, CentRounding.RoundHalfUp(decimal.Parse(cents, CultureInfo.InvariantCulture)));
    }

    [Fact]
    public void RoundHalfUp_rejects_negative_amounts()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => CentRounding.RoundHalfUp(-0.01m));
    }

    [Theory]
    [InlineData(25, 2, 1)]
    [InlineData(24, 2, 0)]
    [InlineData(5600, 2, 112)]
    [InlineData(100, 10, 10)]
    [InlineData(0, 15, 0)]
    public void PercentOf_rounds_half_up(long cents, decimal percent, long expected)
    {
        Assert.Equal(expected, CentRounding.PercentOf(cents, percent));
    }
}
