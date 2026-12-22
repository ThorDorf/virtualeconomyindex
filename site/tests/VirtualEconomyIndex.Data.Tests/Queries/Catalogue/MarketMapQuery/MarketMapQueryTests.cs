using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using VirtualEconomyIndex.Data.Queries.Catalogue;
using VirtualEconomyIndex.Domain.Pricing;
using VirtualEconomyIndex.Domain.Site;
using VirtualEconomyIndex.Testing;

namespace VirtualEconomyIndex.Data.Tests.Queries.Catalogue.MarketMapQuery;

[Collection(DatabaseCollection.Name)]
[Trait("Category", "Integration")]
public sealed class MarketMapQueryTests(DatabaseFixture fixture) : IAsyncLifetime
{
    private const string RedlinePath = "/cs2/items/ak-47-redline/";
    private const int WholeMarket = 1000;
    private const int MaximumStatements = 3;

    public async Task InitializeAsync() => await fixture.ResetAsync();

    public async Task DisposeAsync() => await fixture.ResetAsync();

    [Fact]
    public async Task Items_come_by_descending_listed_value_and_link_to_a_served_page()
    {
        var items = await GetAsync("cs2", WholeMarket);

        Assert.True(items.Count > 5);
        Assert.Equal(items.Select(item => item.ListedValue).OrderDescending(), items.Select(item => item.ListedValue));
        Assert.Contains(items, item => item.PagePath == RedlinePath);
        Assert.Contains(items, item => item.PagePath.StartsWith("/cs2/cases/", StringComparison.Ordinal));
        Assert.Equal(items.Count, items.Select(item => item.PagePath).Distinct().Count());
        Assert.All(items, item => Assert.True(item.Price.Amount > 0m));
        Assert.Equal(items.Take(3), await GetAsync("cs2", 3));
    }

    [Fact]
    public async Task An_item_whose_page_is_hidden_is_left_out()
    {
        await using (var context = fixture.CreateContext())
        {
            await context.Set<PageIndexState>()
                .Where(state => state.UrlPath == RedlinePath)
                .ExecuteUpdateAsync(update => update.SetProperty(state => state.State, IndexState.Hidden));
        }

        Assert.DoesNotContain(await GetAsync("cs2", WholeMarket), item => item.PagePath == RedlinePath);
    }

    [Fact]
    public async Task The_longer_changes_use_the_newest_close_at_or_before_the_day_and_are_null_without_one()
    {
        decimal price;
        await using (var context = fixture.CreateContext())
        {
            var variantIdentifier = await context.Set<Domain.Catalogue.Item>().Where(item => item.Slug == "ak-47-redline").Select(item => item.DefaultVariantIdentifier!.Value).SingleAsync();
            price = (await context.Set<ReferencePrice>().SingleAsync(row => row.VariantIdentifier == variantIdentifier)).Price!.Value;
            await context.Set<ReferencePriceDaily>().Where(daily => daily.VariantIdentifier == variantIdentifier).ExecuteDeleteAsync();
            var today = DateOnly.FromDateTime(DatabaseFixture.SampleNowUtc);
            context.AddRange(
                Close(variantIdentifier, today.AddDays(-89), price * 8),
                Close(variantIdentifier, today.AddDays(-92), price * 2),
                Close(variantIdentifier, today.AddDays(-93), price * 4),
                Close(variantIdentifier, today.AddDays(-373), price));
            await context.SaveChangesAsync();
        }

        var redline = (await GetAsync("cs2", WholeMarket)).Single(item => item.PagePath == RedlinePath);

        Assert.Equal(price, redline.Price.Amount);
        Assert.Equal(-50m, redline.ChangePercent90Days);
        Assert.Null(redline.ChangePercent365Days);
    }

    [Fact]
    public async Task An_unknown_game_has_no_items() => Assert.Empty(await GetAsync("unknown-game", WholeMarket));

    [Fact]
    public async Task It_runs_at_most_three_statements_and_none_when_cached()
    {
        await using var provider = CreateProvider();
        var query = provider.GetRequiredService<IMarketMapQuery>();

        fixture.StatementCounter.Reset();
        await query.GetAsync("cs2", 60, CancellationToken.None);
        var statementsOfFirstCall = fixture.StatementCounter.Count;
        await query.GetAsync("cs2", 60, CancellationToken.None);

        Assert.InRange(statementsOfFirstCall, 1, MaximumStatements);
        Assert.Equal(statementsOfFirstCall, fixture.StatementCounter.Count);
    }

    private static ReferencePriceDaily Close(int variantIdentifier, DateOnly date, decimal price) =>
        new() { VariantIdentifier = variantIdentifier, PriceDate = date, OpenPrice = price, HighPrice = price, LowPrice = price, ClosePrice = price, MarketplaceCount = 1 };

    private ServiceProvider CreateProvider() =>
        fixture.CreateServiceProvider(services => services.AddMarketMapQuery(fixture.SampleConfiguration));

    private async Task<IReadOnlyList<MarketMapItemReadModel>> GetAsync(string gameSlug, int maximumItemCount)
    {
        await using var provider = CreateProvider();
        return await provider.GetRequiredService<IMarketMapQuery>().GetAsync(gameSlug, maximumItemCount, CancellationToken.None);
    }
}
