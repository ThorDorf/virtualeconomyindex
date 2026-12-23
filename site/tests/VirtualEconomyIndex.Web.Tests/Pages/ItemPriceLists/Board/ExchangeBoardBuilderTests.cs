using Microsoft.Extensions.DependencyInjection;
using VirtualEconomyIndex.Data.Queries.Pricing;
using VirtualEconomyIndex.Web.Components.Formatting;
using VirtualEconomyIndex.Web.Pages.ItemPriceLists.Board;
using VirtualEconomyIndex.Web.Tests.Hosting;

namespace VirtualEconomyIndex.Web.Tests.Pages.ItemPriceLists.Board;

/// <summary>The exchange board with the shipped configuration.</summary>
public sealed class ExchangeBoardBuilderTests
{
    [Fact]
    public void Prices_show_every_digit_and_turn_over_only_when_they_changed()
    {
        var board = Build(Row("Twisted bow", 1_385_076_529m, 1_386_000_000m), Row("Blood rune", 284m, 284m))!;

        Assert.Equal(["1,385,076,529", "284"], board.Rows.Select(row => row.Price.Text));
        Assert.Equal(["1,386,000,000", null], board.Rows.Select(row => row.PreviousPrice));
        Assert.Equal("1385076529", board.Rows[0].Price.SortValue);
        Assert.Equal(ChangeDirection.Loss, board.Rows[0].Line.Direction);
    }

    [Fact]
    public void Changes_have_a_sign_and_a_colour_and_a_missing_one_has_no_value_to_sort_by()
    {
        var row = Build(Row("Twisted bow", 110m, 100m))!.Rows[0];

        Assert.Equal(("+10.0%", "10", "change-figure--gain"), (row.MonthChange.Text, row.MonthChange.SortValue, row.MonthChange.Style));
        Assert.Null(row.WindowChange.SortValue);
        Assert.Null(row.WindowChange.Style);
    }

    [Fact]
    public void An_excerpt_leads_to_the_whole_list()
    {
        var rows = Enumerable.Range(1, 12).Select(number => Row("Item " + number, 100m, 100m)).ToArray();

        Assert.Equal(12, Build(rows)!.Rows.Count);
        Assert.Null(Build(rows)!.Link);
        var excerpt = Build(10, rows)!;
        Assert.Equal(10, excerpt.Rows.Count);
        Assert.Equal("/osrs/prices/most-traded/", excerpt.Link!.Url);
        Assert.Contains("12", excerpt.Link.Text, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("osrs", "Gold traded a day", "1,000,000")]
    [InlineData("gw2", "Gold traded a day", "100")]
    [InlineData("warframe", "Platinum traded a day", "1,000,000")]
    public void The_value_traded_is_counted_in_the_money_of_its_heading(string gameSlug, string heading, string expected)
    {
        var board = Build(gameSlug, null, Row("Item", 100_000m, 100_000m))!;

        Assert.Equal((heading, expected), (board.DailyValueLabel, board.Rows[0].DailyValue.Text));
    }

    [Fact]
    public void Without_trades_there_is_no_board() => Assert.Null(Build());

    private static ExchangeBoardContent? Build(params ItemPriceListRowReadModel[] rows) => Build(null, rows);

    private static ExchangeBoardContent? Build(int? maximumRows, params ItemPriceListRowReadModel[] rows) => Build("osrs", maximumRows, rows);

    private static ExchangeBoardContent? Build(string gameSlug, int? maximumRows, params ItemPriceListRowReadModel[] rows)
    {
        using var factory = new HostingWebApplicationFactory();
        using var scope = factory.Services.CreateScope();
        var builder = scope.ServiceProvider.GetRequiredService<ExchangeBoardBuilder>();
        Assert.Equal("most-traded", builder.FindListSlug("osrs"));
        Assert.Null(builder.FindListSlug("cs2"));
        return builder.Build(
            gameSlug,
            "most-traded",
            new ItemPriceListReadModel(20, "Old School RuneScape", new DateOnly(2026, 12, 21), rows) { TotalDailyValue = 1_400_000_000_000m, TotalItemCount = 215 },
            maximumRows);
    }

    private static ItemPriceListRowReadModel Row(string name, decimal price, decimal previousPrice) =>
        new(name, null, price, previousPrice, null, 10m, 10m * price, []) { MonthCloses = [previousPrice, price] };
}
