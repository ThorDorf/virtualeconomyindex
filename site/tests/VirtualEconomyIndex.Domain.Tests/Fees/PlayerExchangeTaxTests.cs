using VirtualEconomyIndex.Domain.Calculators.PlayerExchange;

namespace VirtualEconomyIndex.Domain.Tests.Fees;

public sealed class PlayerExchangeTaxTests
{
    private static readonly PlayerExchangeTax GrandExchange = new(2m, StartPrice: 50m, Maximum: 5_000_000m, IsRoundedDown: true);

    [Theory]
    [InlineData(49, 49)]
    [InlineData(99, 98)]
    [InlineData(1_000_000, 980_000)]
    [InlineData(400_000_000, 395_000_000)]
    public void TheSellerKeepsThePriceLessTheTax(int price, int expected) => Assert.Equal(expected, GrandExchange.After(price));

    [Fact]
    public void AFlipPaysTheTaxOnTheSale()
    {
        Assert.Equal(2_581_296m, GrandExchange.FlipProfit(1_381_297_000m, 1_388_878_296m));
        Assert.Equal(-1_615m, GrandExchange.FlipProfit(695_000m, 707_535m));
        Assert.Equal(4m, new PlayerExchangeTax(7.5m, OrderFeePercent: 3m).FlipProfit(800m, 925m), 0);
    }
}
