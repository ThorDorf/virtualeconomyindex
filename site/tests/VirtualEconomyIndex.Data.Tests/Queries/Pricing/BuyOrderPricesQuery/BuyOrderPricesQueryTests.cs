using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using VirtualEconomyIndex.Data.Queries.Pricing;
using VirtualEconomyIndex.Domain.Catalogue;
using VirtualEconomyIndex.Domain.Pricing;
using VirtualEconomyIndex.Domain.Site;
using VirtualEconomyIndex.Testing;

namespace VirtualEconomyIndex.Data.Tests.Queries.Pricing.BuyOrderPricesQuery;

[Collection(DatabaseCollection.Name)]
[Trait("Category", "Integration")]
public sealed class BuyOrderPricesQueryTests(DatabaseFixture fixture) : IAsyncLifetime
{
    private const string RedlinePath = "/cs2/items/ak-47-redline/";

    private string name = string.Empty;

    public async Task InitializeAsync()
    {
        await fixture.ResetAsync();
        await using var context = fixture.CreateContext();
        var item = await context.Set<Item>().Where(candidate => candidate.Slug == "ak-47-redline").Select(candidate => new { candidate.Name, candidate.DefaultVariantIdentifier }).SingleAsync();
        name = item.Name;

        // One marketplace, as in a game with a market of its own.
        var listings = context.Set<MarketplaceListingSummary>().Where(listing => listing.VariantIdentifier == item.DefaultVariantIdentifier);
        var kept = await listings.MinAsync(listing => listing.MarketplaceIdentifier);
        await listings.Where(listing => listing.MarketplaceIdentifier != kept).ExecuteDeleteAsync();
        await SetPricesAsync(100m, 90m);
    }

    public async Task DisposeAsync() => await fixture.ResetAsync();

    [Fact]
    public async Task A_named_item_has_its_two_prices_and_its_page() =>
        Assert.Equal([new BuyOrderPriceReadModel(name, RedlinePath, 100m, 90m)], await GetAsync("cs2"));

    [Fact]
    public async Task An_item_without_a_cheaper_buy_order_or_without_a_page_is_left_out()
    {
        await SetPricesAsync(100m, 100m);
        Assert.Empty(await GetAsync("cs2"));

        await SetPricesAsync(100m, null);
        Assert.Empty(await GetAsync("cs2"));

        await SetPricesAsync(100m, 90m);
        await using var context = fixture.CreateContext();
        await context.Set<PageIndexState>().Where(state => state.UrlPath == RedlinePath).ExecuteUpdateAsync(update => update.SetProperty(state => state.State, IndexState.Hidden));
        Assert.Empty(await GetAsync("cs2"));
    }

    [Fact]
    public async Task An_unknown_game_has_no_items() => Assert.Empty(await GetAsync("unknown-game"));

    private async Task SetPricesAsync(decimal lowest, decimal? highestBuyOrder)
    {
        await using var context = fixture.CreateContext();
        var variantIdentifier = await context.Set<Item>().Where(item => item.Slug == "ak-47-redline").Select(item => item.DefaultVariantIdentifier!.Value).SingleAsync();
        await context.Set<MarketplaceListingSummary>()
            .Where(listing => listing.VariantIdentifier == variantIdentifier)
            .ExecuteUpdateAsync(update => update.SetProperty(listing => listing.LowestPrice, lowest).SetProperty(listing => listing.HighestBuyOrderPrice, highestBuyOrder));
    }

    // A new provider each time, so nothing comes from the cache.
    private async Task<IReadOnlyList<BuyOrderPriceReadModel>> GetAsync(string gameSlug)
    {
        await using var provider = fixture.CreateServiceProvider(services => new BuyOrderPricesQueryModule().Register(services, fixture.SampleConfiguration, null!));
        return await provider.GetRequiredService<IBuyOrderPricesQuery>().GetAsync(gameSlug, [name, "No Such Item"], CancellationToken.None);
    }
}
