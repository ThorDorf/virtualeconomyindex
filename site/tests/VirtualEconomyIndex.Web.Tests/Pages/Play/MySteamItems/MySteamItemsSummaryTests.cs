using VirtualEconomyIndex.Web.Pages.Play.MySteamItems;

namespace VirtualEconomyIndex.Web.Tests.Pages.Play.MySteamItems;

public sealed class MySteamItemsSummaryTests
{
    private static readonly MySteamItemsOptions Options = new();

    [Fact]
    public void AddsUpEveryPieceAndTheYear()
    {
        var summary = Create(Item("Case", 100, 1.5m, 1m), Item("Knife", 1, 200m, 300m));

        Assert.Equal((350m, 101, -50m, -12.5m), (summary.Total, summary.PieceCount, summary.Change, summary.ChangePercent));
        Assert.Equal(["Knife", "Case"], summary.Items.Select(item => item.Title));
        Assert.Equal("Case", summary.BestKeep?.Title);
    }

    [Theory]
    [InlineData(5, true, true)]
    [InlineData(50, false, true)]
    [InlineData(300, false, false)]
    public void SaysOnlyWhatTheKnownItemsProve(int unknownPrice, bool hasAmount, bool hasPercent)
    {
        var summary = Create(Item("Known", 1, 100m, 100m), Item("Unknown", 1, unknownPrice, null));

        Assert.Equal((hasAmount, hasPercent), (summary.Change is not null, summary.ChangePercent is not null));
    }

    [Fact]
    public void BestKeepIsNeitherACentItemNorAWrongPrice()
    {
        var summary = Create(Item("Cents", 1, 0.09m, 0.01m), Item("Wrong", 1, 500m, 2m), Item("Good", 1, 12m, 10m));

        Assert.Equal("Good", summary.BestKeep?.Title);
    }

    private static MySteamItemsSummary Create(params MySteamItemsItem[] items) => MySteamItemsSummary.Create(2026, items, Options);

    private static MySteamItemsItem Item(string title, int quantity, decimal price, decimal? startPrice) => new(title, string.Empty, null, null, quantity, price, startPrice);
}
