using Microsoft.Extensions.DependencyInjection;
using VirtualEconomyIndex.Data.Queries.Pricing;
using VirtualEconomyIndex.Web.Pages.ItemPriceLists.List;
using VirtualEconomyIndex.Web.Tests.Hosting;

namespace VirtualEconomyIndex.Web.Tests.Pages.ItemPriceLists.List;

/// <summary>The four Prayer training methods with the shipped configuration; every expected value is worked out by hand.</summary>
public sealed class ItemPriceListMethodComparisonBuilderTests
{
    private static readonly ItemPriceListRowReadModel[] Materials =
        [Row("Jug of wine", 10m), Row("Sunfire splinters", 100m), Row("Soul rune", 200m), Row("Blood rune", 300m), Row("Nature rune", 100m)];

    [Fact]
    public void Dragon_bones_cost_the_units_and_materials_of_each_method()
    {
        var comparison = Build([Row("Dragon bones", 4000m, 1_000_000m)], Materials)!;

        // 13,034,431 experience: 51,724 bones of 252, 37,456 of 58 x 6 = 348, and 25,862 of 504.
        // The shards are 37,456 x 58 = 2,172,448, so 5,432 jugs of 10 + 2 x 100 = 210.
        var row = Assert.Single(comparison.Tables).Rows[0];
        Assert.Equal("206.9M", Value(row.Cells["gilded-altar"].ToString()));
        Assert.Equal("151.0M", Value(row.Cells["bone-shards"].ToString()));
        Assert.Equal("103.4M", Value(row.Cells["chaos-altar"].ToString()));
        Assert.Equal(["Chaos altar", "Bone shards", "Gilded altar"], comparison.Bars.Select(bar => bar.Name));
        Assert.Equal(["25,862 × Dragon bones. In the Wilderness, where other players can kill you", "37,456 × Dragon bones", "51,724 × Dragon bones"], comparison.Bars.Select(bar => bar.Note));
        Assert.Equal([50, 73, 100], comparison.Bars.Select(bar => bar.LengthPercent));
        Assert.Contains("103.4M more than the chaos altar", comparison.Example!.Replace("$", string.Empty, StringComparison.Ordinal), StringComparison.Ordinal);
    }

    [Fact]
    public void An_ensouled_head_costs_the_head_and_the_runes_of_its_spell()
    {
        var comparison = Build([], [.. Materials, Row("Ensouled dragon head", 9000m), Row("Ensouled hellhound head", 9000m)])!;

        // 8,356 heads of 1,560 with 4 x 200 + 2 x 300 + 4 x 100 = 1,800 in runes: 90.2M.
        // 10,863 heads of 1,200 with 2 x 200 + 300 + 3 x 100 = 1,000 in runes: 108.6M.
        var rows = Assert.Single(comparison.Tables).Rows;
        Assert.Equal(["90.2M", "108.6M"], rows.Select(row => Value(row.Cells["highestLevel"].ToString())));
        Assert.Equal(["8,356", "10,863"], rows.Select(row => row.Cells["units"].ToString()));
        Assert.Equal(["90", "72"], rows.Select(row => row.Cells["level"].ToString()));
        Assert.Null(comparison.Example);
    }

    [Fact]
    public void An_item_that_is_hardly_traded_does_not_lead_its_method()
    {
        var comparison = Build([Row("Big bones", 300m, 100m), Row("Dragon bones", 4000m, 1_000_000m)], [])!;

        Assert.All(comparison.Bars, bar => Assert.Contains("Dragon bones", bar.Note, StringComparison.Ordinal));
        Assert.DoesNotContain(comparison.Bars, bar => bar.Note.Contains("Fewer", StringComparison.Ordinal));
        Assert.Contains("Big bones", comparison.Tables[0].Rows[0].Cells["name"].ToString(), StringComparison.Ordinal);
    }

    [Theory]
    [InlineData(null)]
    [InlineData(100)]
    public void A_method_with_too_few_trades_says_so(int? dailyVolume)
    {
        var comparison = Build([Row("Big bones", 300m, dailyVolume)], [])!;

        Assert.All(comparison.Bars, bar => Assert.Contains("Fewer than that are traded in 30 days", bar.Note, StringComparison.Ordinal));
    }

    [Fact]
    public void A_method_without_the_price_of_a_material_is_left_out_instead_of_shown_too_cheap()
    {
        var comparison = Build([Row("Dragon bones", 4000m)], [Row("Jug of wine", 10m), Row("Ensouled dragon head", 9000m)])!;

        Assert.Equal(["Chaos altar", "Gilded altar"], comparison.Bars.Select(bar => bar.Name));
        Assert.Null(comparison.Example);
        Assert.Null(Build([], []));
        Assert.Null(Build([Row("Fire rune", 5m)], [], "runes"));
    }

    private static string Value(string? cell) => cell!.TrimStart('$');

    private static ItemPriceListMethodComparison? Build(ItemPriceListRowReadModel[] rows, ItemPriceListRowReadModel[] methodRows, string listSlug = "prayer-training")
    {
        using var factory = new HostingWebApplicationFactory();
        using var scope = factory.Services.CreateScope();
        return scope.ServiceProvider.GetRequiredService<ItemPriceListMethodComparisonBuilder>()
            .Build("osrs", listSlug, List(rows), List(methodRows));
    }

    private static ItemPriceListReadModel List(ItemPriceListRowReadModel[] rows) => new(20, "Old School RuneScape", new DateOnly(2026, 12, 21), rows);

    private static ItemPriceListRowReadModel Row(string name, decimal price, decimal? dailyVolume = null) => new(name, null, price, null, null, dailyVolume, null, []);
}
