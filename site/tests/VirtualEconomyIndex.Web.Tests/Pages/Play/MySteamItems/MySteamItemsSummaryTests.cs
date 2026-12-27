using VirtualEconomyIndex.Web.Pages.Play.MySteamItems;

namespace VirtualEconomyIndex.Web.Tests.Pages.Play.MySteamItems;

public sealed class MySteamItemsSummaryTests
{
    private static readonly MySteamItemsOptions Options = new();

    [Fact]
    public void AddsUpTheCashOfEveryPieceAndLeavesOutWhatNobodyBuys()
    {
        var summary = Create(
            Item("Case", 100, 1.5m, 1m) with { Cash = 1.4m },
            Item("Knife", 1, 200m, 300m) with { Cash = 180m },
            Item("Only on Steam", 3, 900m, null) with { Cash = null });

        Assert.Equal((320m, 101, 3), (summary.Cash, summary.PieceCount, summary.UnsoldPieceCount));
        Assert.Equal(["Knife", "Case", "Only on Steam"], summary.Items.Select(item => item.Title));
    }

    [Theory]
    [InlineData(5, true)]
    [InlineData(300, false)]
    public void SaysOnlyWhatTheKnownItemsProve(int unknownPrice, bool hasPercent) =>
        Assert.Equal(hasPercent, Create(Item("Known", 1, 100m, 100m), Item("Unknown", 1, unknownPrice, null)).ChangePercent is not null);

    [Fact]
    public void BestKeepIsNeitherACentItemNorAWrongPrice()
    {
        var summary = Create(Item("Cents", 1, 0.09m, 0.01m), Item("Wrong", 1, 500m, 2m), Item("Good", 1, 12m, 10m));

        Assert.Equal("Good", summary.BestKeep?.Title);
    }

    private static MySteamItemsSummary Create(params MySteamItemsItem[] items) => MySteamItemsSummary.Create(items, Options);

    private static MySteamItemsItem Item(string title, int quantity, decimal price, decimal? startPrice) =>
        new(1, title, string.Empty, null, null, quantity, price, startPrice, price, "Somewhere");
}
