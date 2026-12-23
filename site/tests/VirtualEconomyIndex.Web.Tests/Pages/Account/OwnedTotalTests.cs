using VirtualEconomyIndex.Data.Queries;
using VirtualEconomyIndex.Data.Queries.Pricing;
using VirtualEconomyIndex.Web.Pages.Account.Watchlist;

namespace VirtualEconomyIndex.Web.Tests.Pages.Account;

public sealed class OwnedTotalTests
{
    private const int MinimumKnownPercent = 90;
    private static readonly DateOnly Today = new(2026, 12, 23);

    [Fact]
    public void NeverAddsTwoCurrencies()
    {
        var totals = Create(Item("Bow", "OSRSCOINS", 1, 1000m), Item("Rune", "OSRSCOINS", 50, 2m), Item("Case", "USD", 3, 1.5m), Item("No price", "USD", 9, null));

        Assert.Equal([("USD", 4.5m), ("OSRSCOINS", 1100m)], totals.Select(total => (total.CurrencyCode, total.Value)));
    }

    [Fact]
    public void AddsUpTheChangeOfEveryPiece()
    {
        var total = Assert.Single(Create(Item("Up", "USD", 2, 110m, 10m), Item("Down", "USD", 1, 90m, -10m)));

        Assert.Equal((10m, 3.33m), (total.Change, decimal.Round(total.ChangePercent!.Value, 2)));
    }

    [Theory]
    [InlineData(5, true)]
    [InlineData(50, false)]
    public void SaysNoChangeWhereTooMuchIsUnknown(int unknownPrice, bool hasChange)
    {
        var total = Assert.Single(Create(Item("Known", "USD", 1, 100m, 5m), Item("Unknown", "USD", 1, unknownPrice)));

        Assert.Equal(hasChange, total.Change is not null);
    }

    [Fact]
    public void AMissingDayOrAYoungItemIsNoJumpInTheLine()
    {
        var old = Item("Old", "USD", 10, 12m, null, (3, 10m), (1, 11m));
        var young = Item("Young", "USD", 1, 5m, null, (1, 4m));
        var total = Assert.Single(Create(old, young, Item("Middle", "USD", 1, 1m, null, (2, 1m))));

        Assert.Equal([(3, 105m), (2, 105m), (1, 115m), (0, 126m)], total.Points.Select(point => (Today.DayNumber - point.Date.DayNumber, point.Value)));
    }

    private static IReadOnlyList<OwnedTotal> Create(params OwnedItem[] items) => OwnedTotal.Create(items, Today, MinimumKnownPercent, "USD");

    private static OwnedItem Item(string name, string currency, int quantity, decimal? price, decimal? change = null, params (int DaysAgo, decimal Price)[] closes) => new(
        new WatchedItemReadModel(
            name, Today, name, null, null, "game", 1, 1, name, null, null, currency, price, true, null, change, null,
            [.. closes.Select(close => new SparklinePointReadModel(Today.AddDays(-close.DaysAgo), close.Price))]),
        quantity);
}
