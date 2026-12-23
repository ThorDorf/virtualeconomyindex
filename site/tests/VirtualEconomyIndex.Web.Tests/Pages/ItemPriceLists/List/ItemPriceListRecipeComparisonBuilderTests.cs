using Microsoft.Extensions.DependencyInjection;
using VirtualEconomyIndex.Data.Queries.Pricing;
using VirtualEconomyIndex.Web.Components.Stage;
using VirtualEconomyIndex.Web.Pages.ItemPriceLists.List;
using VirtualEconomyIndex.Web.Tests.Hosting;

namespace VirtualEconomyIndex.Web.Tests.Pages.ItemPriceLists.List;

/// <summary>The recipes of Herblore, Construction and Crafting with the shipped configuration; every expected value is worked out by hand.</summary>
public sealed class ItemPriceListRecipeComparisonBuilderTests
{
    private static readonly DateOnly LastDate = new(2026, 12, 21);

    [Fact]
    public void A_potion_costs_its_ingredients_less_three_quarters_of_a_full_one_after_the_tax()
    {
        var comparison = Build("herblore-training", Row("Ranarr potion (unf)", 6000m), Row("Snape grass", 300m), Row("Prayer potion(4)", 8000m)).Comparison!;

        // 148,965 potions of 87.5. Each takes 6,300 and gives 0.75 x (8,000 - 160) = 5,880, so it costs 420: 62.6M.
        var cells = Assert.Single(Assert.Single(comparison.Tables).Rows).Cells;
        Assert.Equal("62.6M", Value(cells["highestLevel"].ToString()));
        Assert.Equal("938.5M", Value(cells["spent"].ToString()));
        Assert.Equal("4.8 gp", cells["perExperience"].ToString());
        Assert.Equal("148,965", cells["units"].ToString());
        Assert.StartsWith("Make 148,965, from level 38", Assert.Single(comparison.Bars).Note, StringComparison.Ordinal);
    }

    [Fact]
    public void A_recipe_that_earns_gold_has_no_bar_and_turns_the_stage_into_a_profit()
    {
        var (comparison, builder) = Build("crafting-training", Row("Uncut sapphire", 300m), Row("Sapphire", 400m), Row("Uncut emerald", 500m), Row("Emerald", 500m));

        // 260,689 sapphires earn 400 - 8 - 300 = 92 each; 193,103 emeralds lose the tax of 10 each.
        Assert.Equal(["Cut sapphires", "Cut emeralds"], comparison!.Bars.Select(bar => bar.Name));
        Assert.Equal([0, 100], comparison.Bars.Select(bar => bar.LengthPercent));
        Assert.Equal([(-23_983_388m, 260_689m, 20), (1_931_030m, 193_103m, 27)], comparison.Bars.Select(bar => (bar.Cost, bar.Units, bar.RequiredLevel!.Value)));
        Assert.Equal("earns 24.0M", comparison.Bars[0].CostText.Replace("$", string.Empty, StringComparison.Ordinal));
        var stage = builder.WithLead(new StageContent("Crafting"), comparison.Lead!);
        Assert.Equal("24.0M", stage.Number);
        Assert.Equal("gp profit", stage.Unit);
        Assert.Equal("Cut sapphires, from level 20", stage.Note);
    }

    [Fact]
    public void Construction_counts_the_wage_of_the_servant_and_has_nothing_to_sell()
    {
        var table = Assert.Single(Build("construction-training", Row("Mahogany plank", 1900m), Row("Steel bar", 500m)).Comparison!.Tables);

        // 37,661 planks for customers, each with 0.04 of a steel bar: 72.3M; 15,518 tables of 6 planks with 288 for the servant: 181.4M.
        Assert.Equal(["Mahogany Homes, mahogany (hardly traded)", "Mahogany tables (hardly traded)"], table.Rows.Select(row => row.Cells["name"].ToString()));
        Assert.Equal(["72.3M", "181.4M"], table.Rows.Select(row => Value(row.Cells["highestLevel"].ToString())));
        Assert.DoesNotContain(table.Columns, column => column.Key == "spent");
    }

    [Fact]
    public void Prices_are_averages_of_a_week_and_the_line_ends_at_the_cost()
    {
        var closes = Enumerable.Range(0, 14).Select(day => new ItemPriceListCloseReadModel(LastDate.AddDays(day - 13), day < 7 ? 100m : day == 13 ? 800m : 100m)).ToList();
        var lead = Build("construction-training", Row("Oak plank", 800m) with { Closes = closes }, Row("Steel bar", 0m) with { Closes = [.. closes.Select(close => close with { Price = 0m })] }).Comparison!.Lead!;

        // The last week holds six days of 100 and one of 800: 200 on average, for 65,173 planks.
        Assert.Equal(65_173m * 200m, lead.Cost);
        Assert.Equal(lead.Cost, lead.Points[^1].Value);
        Assert.Equal(65_173m * 100m, lead.Points[0].Value);
        Assert.Equal(14, lead.Points.Count);
    }

    [Fact]
    public void A_part_with_a_short_history_is_priced_by_its_week_and_not_by_its_last_day()
    {
        var closes = Enumerable.Range(0, 7).Select(day => new ItemPriceListCloseReadModel(LastDate.AddDays(day - 6), day == 6 ? 800m : 100m)).ToList();
        var lead = Build("construction-training", Row("Oak plank", 800m) with { RecentCloses = closes }, Row("Steel bar", 0m)).Comparison!.Lead!;

        Assert.Equal(65_173m * 200m, lead.Cost);
    }

    [Fact]
    public void A_recipe_leads_only_when_all_its_parts_are_traded_enough()
    {
        var comparison = Build(
            "crafting-training",
            Row("Molten glass", 100m, 1_000_000m), Row("Light orb", 400m, 50m), Row("Lantern lens", 90m, 1_000_000m)).Comparison!;

        Assert.Equal("Lantern lenses", Assert.Single(comparison.Bars).Name);
        Assert.Equal("Light orbs (hardly traded)", comparison.Tables[0].Rows[0].Cells["name"].ToString());
    }

    [Fact]
    public void A_recipe_for_a_high_level_does_not_open_the_page()
    {
        var comparison = Build("crafting-training", Row("Amethyst", 100m), Row("Amethyst javelin tips", 100m), Row("Uncut ruby", 500m), Row("Ruby", 500m)).Comparison!;

        Assert.Equal("Amethyst javelin tips", comparison.Bars[0].Name);
        Assert.Equal("Cut rubies", comparison.Lead!.Title);
        Assert.Equal("Ruby", comparison.Lead.Item.Name);
    }

    [Fact]
    public void A_recipe_without_the_price_of_a_part_is_left_out()
    {
        Assert.Null(Build("herblore-training", Row("Ranarr potion (unf)", 6000m), Row("Prayer potion(4)", 8000m)).Comparison);
        Assert.Null(Build("herblore-training").Comparison);
    }

    [Theory]
    [InlineData(49, 49)]
    [InlineData(50, 49)]
    [InlineData(149, 147)]
    [InlineData(1_000_000_000, 995_000_000)]
    public void The_tax_is_rounded_down_starts_at_50_and_has_a_limit(int price, int kept)
    {
        var game = new ItemPriceListGameOptions { SaleTaxPercent = 2m, SaleTaxStartPrice = 50m, MaximumSaleTax = 5_000_000m };

        Assert.Equal(kept, game.AfterSaleTax(price));
    }

    private static string Value(string? cell) => cell!.TrimStart('$');

    private static (ItemPriceListMethodComparison? Comparison, ItemPriceListRecipeComparisonBuilder Builder) Build(string listSlug, params ItemPriceListRowReadModel[] rows)
    {
        using var factory = new HostingWebApplicationFactory();
        using var scope = factory.Services.CreateScope();
        var builder = scope.ServiceProvider.GetRequiredService<ItemPriceListRecipeComparisonBuilder>();
        return (builder.Build("osrs", listSlug, new ItemPriceListReadModel(20, "Old School RuneScape", LastDate, rows)), builder);
    }

    private static ItemPriceListRowReadModel Row(string name, decimal price, decimal? dailyVolume = null) => new(name, null, price, null, null, dailyVolume, null, []);
}
