using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using VirtualEconomyIndex.Data.Queries.Pricing;
using VirtualEconomyIndex.Web.Components.Formatting;
using VirtualEconomyIndex.Web.Pages.ItemPriceLists.List;
using VirtualEconomyIndex.Web.Tests.Components.Formatting;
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
        Assert.Equal(["Dragon bones", "Superior dragon bones"], view.Tiles.Select(tile => tile.ItemName));
        Assert.Equal(["+168%", "−17.4%"], view.Tiles.Select(tile => tile.Value));
    }

    [Fact]
    public void The_stage_of_a_training_list_shows_the_cheapest_experience_and_its_line_in_the_same_unit()
    {
        var stage = Build("prayer-training", Row("Dragon bones", 3954m, 1474m), Row("Big bones", 308m, 299m)).Stage;

        Assert.Equal("5.9", stage.Number);
        Assert.Equal(5.87m, Math.Round(stage.Points![^1].Value, 2));
        Assert.Equal(1, stage.PointFormat!.Decimals);
        Assert.Contains("Big bones", stage.Note, StringComparison.Ordinal);
        Assert.Equal("/osrs/prices/prayer-training/", Assert.Single(stage.Choices!, choice => choice.IsCurrent).Url);
        Assert.Equal(8, stage.Choices!.Count);
    }

    [Fact]
    public void The_stage_of_a_training_list_skips_an_item_that_is_hardly_traded()
    {
        var stage = Build("prayer-training", Row("Dragon bones", 3954m, 1474m) with { DailyVolume = 100_000m }, Row("Big bones", 308m, 299m) with { DailyVolume = 100m }).Stage;

        Assert.Equal("Dragon bones on a gilded altar", stage.Note);
    }

    [Fact]
    public void The_stage_of_other_named_items_shows_the_largest_move_in_either_direction()
    {
        var view = Build("runes", Row("Fire rune", 5m, 5m), Row("Wrath rune", 600m, 500m), Row("Soul rune", 100m, 400m));

        Assert.Equal("100", view.Stage.Number);
        Assert.Equal(-75m, view.Stage.ChangePercent);

        // The fall is on the stage, so it is not repeated below it.
        Assert.Equal(["Wrath rune"], view.Tiles.Select(tile => tile.ItemName));
    }

    [Fact]
    public void A_list_without_a_picture_keeps_its_own_colour()
    {
        Assert.Equal(8, Build("runes", Row("Fire rune", 5m, 4m)).Stage.Tint);
        Assert.Equal(2, Build("prayer-training", Row("Big bones", 308m, 299m)).Stage.Tint);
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
        Assert.Null(view.Stage.Number);
        Assert.Equal(8, view.Stage.Choices!.Count);
    }

    [Fact]
    public void A_currency_with_smaller_coins_is_written_in_those_coins()
    {
        var view = BuildFor("gw2", "GWCOPPER", "most-traded", Row("Glob of Ectoplasm", 1830m, 2000m));

        Assert.Equal("18s 30c", view.Stage.Number);
        Assert.Null(view.Stage.Unit);
        Assert.Contains("trading post", view.Stage.Lead, StringComparison.Ordinal);
    }

    private static ItemPriceListView Build(string listSlug, params ItemPriceListRowReadModel[] rows) =>
        BuildFor("osrs", new FixedPageCurrency().GameCurrencyCode!, listSlug, rows);

    private static ItemPriceListView BuildFor(string gameSlug, string currencyCode, string listSlug, params ItemPriceListRowReadModel[] rows)
    {
        using var baseFactory = new HostingWebApplicationFactory();
        using var factory = baseFactory.WithWebHostBuilder(builder => builder.ConfigureTestServices(services =>
        {
            services.RemoveAll<IDisplayFormatter>();
            services.AddSingleton<IDisplayFormatter>(DisplayFormatterFactory.Create(pageCurrency: new FixedPageCurrency(currencyCode)));
        }));
        using var scope = factory.Services.CreateScope();
        return scope.ServiceProvider.GetRequiredService<ItemPriceListViewBuilder>()
            .Build(gameSlug, listSlug, new ItemPriceListReadModel(20, "Old School RuneScape", LastDate, rows));
    }

    private static ItemPriceListRowReadModel Row(string name, decimal price, decimal priceYearAgo) => new(
        name, null, price, null, priceYearAgo, null, null, [new(LastDate.AddDays(-365), priceYearAgo), new(LastDate, price)]);
}
