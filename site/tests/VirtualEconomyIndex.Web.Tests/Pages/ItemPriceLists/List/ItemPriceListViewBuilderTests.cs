using Microsoft.Extensions.DependencyInjection;
using VirtualEconomyIndex.Data.Queries.Pricing;
using VirtualEconomyIndex.Web.Pages.ItemPriceLists.List;
using VirtualEconomyIndex.Web.Tests.Hosting;

namespace VirtualEconomyIndex.Web.Tests.Pages.ItemPriceLists.List;

/// <summary>The arithmetic of the training list, and the chart, with the shipped configuration.</summary>
public sealed class ItemPriceListViewBuilderTests
{
    private static readonly DateOnly LastDate = new(2026, 12, 21);

    [Fact]
    public void A_training_list_is_ordered_by_the_cost_of_one_experience()
    {
        var view = Build("prayer-training", Row("Dragon bones", 3954m, 1474m), Row("Big bones", 308m, 299m), Row("Superior dragon bones", 19849m, 24023m));

        // 308 / (15 x 3.5) = 5.87, 3954 / (72 x 3.5) = 15.69 and 19849 / (150 x 3.5) = 37.81.
        Assert.Equal(["5.9 gp", "15.7 gp", "37.8 gp"], view.Rows.Select(row => row.Cells["perExperience"].ToString()));
        Assert.Equal("52.5", view.Rows[0].Cells["experience"].ToString());

        // 13,034,431 / 52.5 is 248,275 bones, for 308 each.
        Assert.Contains("76.5M", view.Rows[0].Cells["highestLevel"].ToString(), StringComparison.Ordinal);
        Assert.Equal(["Big bones", "Dragon bones", "Superior dragon bones"], view.Tiles.Select(tile => tile.ItemName));
        Assert.Equal(["5.9 gp", "+168%", "−17.4%"], view.Tiles.Select(tile => tile.Value));
    }

    [Fact]
    public void Every_line_of_the_chart_starts_at_100_and_the_legend_follows_the_line()
    {
        var chart = Build("runes", Row("Fire rune", 5m, 5m), Row("Wrath rune", 600m, 300m)).Chart!;

        Assert.Equal(2, chart.Rendering.Paths.Count);
        Assert.False(chart.Rendering.IsIndexed);
        Assert.Equal(["0.0%", "+100%"], chart.Legend.Select(entry => entry.ChangeText));
        Assert.Contains("Wrath rune +100%", chart.Summary, StringComparison.Ordinal);
    }

    [Fact]
    public void Without_prices_there_is_no_chart_and_no_figure()
    {
        var view = Build("runes");

        Assert.Null(view.Chart);
        Assert.Empty(view.Tiles);
        Assert.Empty(view.Rows);
        Assert.Equal(4, view.OtherLists.Count);
    }

    private static ItemPriceListView Build(string listSlug, params ItemPriceListRowReadModel[] rows)
    {
        using var factory = new HostingWebApplicationFactory();
        using var scope = factory.Services.CreateScope();
        return scope.ServiceProvider.GetRequiredService<ItemPriceListViewBuilder>()
            .Build("osrs", listSlug, new ItemPriceListReadModel(20, "Old School RuneScape", LastDate, rows));
    }

    private static ItemPriceListRowReadModel Row(string name, decimal price, decimal priceYearAgo) => new(
        name, null, price, null, priceYearAgo, null, null, [new(LastDate.AddDays(-365), priceYearAgo), new(LastDate, price)]);
}
