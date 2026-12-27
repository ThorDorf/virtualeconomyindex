using VirtualEconomyIndex.Web.Pages.SteamTradingCards;

namespace VirtualEconomyIndex.Web.Tests.Pages.SteamTradingCards;

public sealed class SteamSaleSeriesTests
{
    private static readonly SteamSaleOptions Sale = new()
    {
        ApplicationIdentifier = 7,
        StartsOn = new DateOnly(2026, 6, 1),
        EndsOn = new DateOnly(2026, 6, 4),
        CardsExpireOn = new DateOnly(2026, 6, 30),
        Cards = [new() { Name = "First" }, new() { Name = "Second" }],
    };

    [Fact]
    public void ASetCostsAllCardsTogetherAndAMissingDayKeepsThePriceBefore()
    {
        var series = Create([(1, 0.10m), (2, 0.20m), (3, 0.15m), (6, 0.90m)], [(2, 0.30m), (6, 0.90m)])!;

        // On the first day the second card has no price yet, so there is no set.
        Assert.Equal([0.50m, 0.45m, 1.80m], series.Days.Select(day => day.SetPrice));
        Assert.Equal(2, series.DayNumberOf(series.Best));
        Assert.Equal(0.45m, series.EndOfSale!.SetPrice);
        Assert.Equal(1.80m, series.Last.SetPrice);
    }

    [Fact]
    public void ASaleThatStillRunsHasNoEnd() => Assert.Null(Create([(1, 0.10m)], [(1, 0.30m)])!.EndOfSale);

    [Fact]
    public void ACardWithoutAnyPriceLeavesTheSaleOut() => Assert.Null(Create([(1, 0.10m)], []));

    private static SteamSaleSeries? Create((int Day, decimal Price)[] first, (int Day, decimal Price)[] second) =>
        SteamSaleSeries.Create(Sale, name => new SteamTradingCardPrices(
            DateTime.UnixEpoch,
            [.. (name == "7-First" ? first : second).Select(day => new SteamTradingCardDay(new DateOnly(2026, 6, day.Day), day.Price, 1))]));
}
