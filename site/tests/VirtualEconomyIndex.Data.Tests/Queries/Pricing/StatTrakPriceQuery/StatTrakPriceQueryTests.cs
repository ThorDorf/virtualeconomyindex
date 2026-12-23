using Microsoft.Extensions.DependencyInjection;
using VirtualEconomyIndex.Data.Queries.Pricing;
using VirtualEconomyIndex.Testing;

namespace VirtualEconomyIndex.Data.Tests.Queries.Pricing.StatTrakPriceQuery;

[Collection(DatabaseCollection.Name)]
[Trait("Category", "Integration")]
public sealed class StatTrakPriceQueryTests(DatabaseFixture fixture)
{
    [Fact]
    public async Task Every_pair_is_the_same_item_in_the_same_exterior()
    {
        var pairs = await GetAsync("cs2", 1);

        var redline = Assert.Single(pairs, pair => pair is { ItemName: "AK-47 | Redline", VariantLabel: "Field-Tested" });
        Assert.Equal(31.65m, redline.NormalPrice);
        Assert.NotEqual(redline.NormalPrice, redline.StatTrakPrice);
        Assert.DoesNotContain(pairs, pair => pair.VariantLabel.Contains("StatTrak", StringComparison.Ordinal));
        Assert.Equal(pairs.Count, pairs.Select(pair => (pair.ItemName, pair.VariantLabel)).Distinct().Count());
        Assert.Equal(pairs.OrderByDescending(pair => pair.NormalPrice).Select(pair => pair.NormalPrice), pairs.Select(pair => pair.NormalPrice));
    }

    [Fact]
    public async Task Too_few_marketplaces_or_an_unknown_game_give_no_pairs()
    {
        Assert.Empty(await GetAsync("cs2", 100));
        Assert.Empty(await GetAsync("no-such-game", 1));
    }

    [Theory]
    [InlineData(10, 15, 50)]
    [InlineData(10, 8, -20)]
    public void The_premium_is_the_difference_in_percent_of_the_normal_price(int normal, int statTrak, int expected) =>
        Assert.Equal(expected, new StatTrakPriceReadModel("Item", "Field-Tested", null, normal, statTrak, DateTime.UnixEpoch).PremiumPercent);

    private async Task<IReadOnlyList<StatTrakPriceReadModel>> GetAsync(string gameSlug, int minimumMarketplaceCount)
    {
        await using var provider = fixture.CreateServiceProvider(services => services.AddStatTrakPriceQuery(fixture.SampleConfiguration));
        return await provider.GetRequiredService<IStatTrakPriceQuery>().GetAsync(gameSlug, minimumMarketplaceCount, CancellationToken.None);
    }
}
