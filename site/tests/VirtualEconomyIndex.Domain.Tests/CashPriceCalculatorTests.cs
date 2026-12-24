using VirtualEconomyIndex.Domain.Calculators.CashPrice;

namespace VirtualEconomyIndex.Domain.Tests;

public sealed class CashPriceCalculatorTests
{
    [Fact]
    public void TakesTheMarketplaceThatLeavesTheMost()
    {
        var best = CashPriceCalculator.Best(10m, [new("Low fee", 9.8m, 2m), new("High fee", 10m, 8m), new("Unknown fee", 11m, null)]);

        Assert.Equal(new CashPriceResult("Low fee", 9.60m), best);
    }

    [Fact]
    public void AnOfferFarAboveOurPriceCountsOnlyUpToIt() =>
        Assert.Equal(9.80m, CashPriceCalculator.Best(10m, [new("Joke", 5000m, 2m)])?.Amount);

    [Theory]
    [InlineData(0.01, 0)]
    [InlineData(0.03, 0.02)]
    [InlineData(1.00, 0.98)]
    public void RoundsTheFeeUpToTheCent(decimal price, decimal left) =>
        Assert.Equal(left, CashPriceCalculator.Best(price, [new("Marketplace", price, 2m)])?.Amount);

    [Fact]
    public void SaysNothingWithoutAKnownFee() => Assert.Null(CashPriceCalculator.Best(10m, [new("Unknown fee", 10m, null)]));
}
