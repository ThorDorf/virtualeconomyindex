using Microsoft.Extensions.DependencyInjection;
using VirtualEconomyIndex.Data.Queries.Content;
using VirtualEconomyIndex.Testing;

namespace VirtualEconomyIndex.Data.Tests.Queries.Content;

[Collection(DatabaseCollection.Name)]
[Trait("Category", "Integration")]
public sealed class StatisticsQueryTests(DatabaseFixture fixture)
{
    [Fact]
    public async Task An_unknown_topic_has_no_figures()
    {
        await using var provider = CreateProvider();

        Assert.Null(await provider.GetRequiredService<IStatisticsQuery>().GetAsync("cs2-weather", CancellationToken.None));
    }

    [Theory]
    [InlineData(StatisticsTopics.CasePrices, "median-case-price,cheapest-case-price,cheapest-case-name,most-expensive-case-price,cases-up-30-days,cases-unchanged-30-days,cases-down-30-days,cases-valued,median-return-ratio,case-index-value")]
    [InlineData(StatisticsTopics.MostExpensiveSkins, "top-price,top-item-name,items-above-100,items-above-1000,items-above-10000")]
    [InlineData(StatisticsTopics.MarketplaceFees, "as-of,marketplaces-tracked,fees-confirmed")]
    [InlineData(StatisticsTopics.SkinPriceTrends, "as-of,cs2-100-value,cs2-100-change-30-days,gainers-share-30-days,unchanged-share-30-days,losers-share-30-days,versions-compared")]
    public async Task A_topic_has_its_figures_with_their_times(string topic, string expectedNames)
    {
        await using var provider = CreateProvider();

        var statistics = await provider.GetRequiredService<IStatisticsQuery>().GetAsync(topic, CancellationToken.None);

        Assert.NotNull(statistics);
        Assert.NotNull(statistics.AsOfUtc);
        Assert.All(statistics.Figures, figure => Assert.StartsWith(topic + ".", figure.Key, StringComparison.Ordinal));
        foreach (var name in expectedNames.Split(','))
        {
            var figure = Assert.Single(statistics.Figures, figure => figure.Key == topic + "." + name);
            Assert.True(figure.HasValue, name);
            Assert.NotNull(figure.ObservedAtUtc);
        }
    }

    [Fact]
    public async Task A_figure_without_data_is_kept_without_a_value()
    {
        // More marketplaces with one fixed fee than the sample has.
        await using var provider = fixture.CreateServiceProvider(services => services
            .AddStatisticsQuery(fixture.SampleConfiguration)
            .PostConfigure<StatisticsOptions>(options => options.MinimumFixedFeeCount = 20));

        var statistics = await provider.GetRequiredService<IStatisticsQuery>().GetAsync(StatisticsTopics.MarketplaceFees, CancellationToken.None);

        var lowest = Assert.Single(statistics!.Figures, figure => figure.Key == "cs2-marketplace-fees.lowest-seller-fee");
        Assert.False(lowest.HasValue);
        Assert.Null(lowest.ObservedAtUtc);
    }

    [Fact]
    public async Task The_cases_agree_with_each_other()
    {
        await using var provider = CreateProvider();

        var statistics = await provider.GetRequiredService<IStatisticsQuery>().GetAsync(StatisticsTopics.CasePrices, CancellationToken.None);

        decimal Value(string name) => statistics!.Figures.Single(figure => figure.Key == "cs2-case-prices." + name).Value!.Value;
        Assert.InRange(Value("median-case-price"), Value("cheapest-case-price"), Value("most-expensive-case-price"));
        Assert.True(Value("cases-up-30-days") + Value("cases-unchanged-30-days") + Value("cases-down-30-days") <= Value("cases-tracked"));
    }

    [Fact]
    public async Task The_ranking_has_each_item_once_by_its_dearest_version_from_several_marketplaces()
    {
        await using var provider = CreateProvider();
        var query = provider.GetRequiredService<IStatisticsQuery>();

        var items = await query.GetMostExpensiveSkinsAsync(10, CancellationToken.None);
        var statistics = await query.GetAsync(StatisticsTopics.MostExpensiveSkins, CancellationToken.None);

        Assert.Equal(10, items.Count);
        Assert.Equal(items.Count, items.Select(item => item.ItemSlug).Distinct().Count());
        Assert.Equal(items.OrderByDescending(item => item.Price.Amount), items);
        Assert.All(items, item => Assert.True(item.MarketplaceCount >= 3));
        Assert.Equal(items[0].Price.Amount, statistics!.Figures.Single(figure => figure.Key == "most-expensive-cs2-skins.top-price").Value);
    }

    private ServiceProvider CreateProvider() =>
        fixture.CreateServiceProvider(services => services.AddStatisticsQuery(fixture.SampleConfiguration));
}
