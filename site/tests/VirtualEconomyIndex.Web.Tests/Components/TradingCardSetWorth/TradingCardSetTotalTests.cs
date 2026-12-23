using VirtualEconomyIndex.Data.Queries;
using VirtualEconomyIndex.Data.Queries.Catalogue;
using VirtualEconomyIndex.Domain.Pricing;
using VirtualEconomyIndex.Web.Components.TradingCardSetWorth;

namespace VirtualEconomyIndex.Web.Tests.Components.TradingCardSetWorth;

public sealed class TradingCardSetTotalTests
{
    private static readonly PriceConfirmationRule Rule = new(20m, 40m, 5, 1m);
    private static readonly DateOnly FirstDay = new(2026, 12, 1);

    [Fact]
    public void ADayWithoutACloseKeepsTheOneBeforeSoThatNoCardLeavesTheTotal()
    {
        var total = TradingCardSetTotal.Of([Card(30m, (0, 10m), (1, 20m), (2, 30m)), Card(100m, (0, 90m), (2, 100m)), Card(5m, (1, 5m))], new PriceConfirmationRule(1000m, 1000m, 1, 1m));

        Assert.Equal(135m, total.Price);
        Assert.Equal([105m, 115m, 135m], total.DailyTotals);
        Assert.Equal(28.57m, Math.Round(total.ChangePercent!.Value, 2));
    }

    [Theory]
    [InlineData(25, 12.5)]
    [InlineData(null, null)]
    public void TheChangeComesFromEveryCardUnlessOneOddSaleMovedOne(int? changePercent, double? expected)
    {
        var total = TradingCardSetTotal.Of(
            [Card(100m, (0, 40m), (1, 100m)) with { ChangePercent30Days = changePercent }, Card(80m, (0, 80m), (1, 80m)) with { ChangePercent30Days = 0m }], Rule);

        Assert.Equal((decimal?)expected, total.ChangePercent);
    }

    [Fact]
    public void ACardWithoutALineLeavesOnlyThePrice()
    {
        var total = TradingCardSetTotal.Of([Card(30m, (0, 10m), (1, 30m)), Card(7m)], Rule);

        Assert.Equal((37m, null), (total.Price, total.ChangePercent));
        Assert.Empty(total.DailyTotals);
    }

    private static ItemListItemReadModel Card(decimal price, params (int Day, decimal Close)[] closes) => new(
        "Card", "card", null, null, null, null, new PriceReadModel(price, "USD", null, null, DateTime.UnixEpoch), null, null, null, 1, 0, 0m,
        [.. closes.Select(close => new SparklinePointReadModel(FirstDay.AddDays(close.Day), close.Close))]);
}
