using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using VirtualEconomyIndex.Data.Queries.Pricing;
using VirtualEconomyIndex.Domain.Pricing;
using VirtualEconomyIndex.Testing;

namespace VirtualEconomyIndex.Data.Tests.Queries.Pricing.TradeRouteQuery;

[Collection(DatabaseCollection.Name)]
[Trait("Category", "Integration")]
public sealed class TradeRouteQueryTests(DatabaseFixture fixture) : IAsyncLifetime
{
    private const decimal Tax = 10m;

    public async Task InitializeAsync() => await fixture.ResetAsync();

    public async Task DisposeAsync() => await fixture.ResetAsync();

    [Fact]
    public async Task A_route_pays_when_the_order_less_the_tax_is_above_the_offer()
    {
        // 111 x 0.9 = 99.90 does not cover the 100 paid; 120 x 0.9 = 108 leaves 8.
        await SetPricesAsync(offer: 100m, order: 111m, quantity: 5, DatabaseFixture.SampleNowUtc);
        Assert.Empty(await GetAsync("cs2", 1));

        await SetPricesAsync(offer: 100m, order: 120m, quantity: 5, DatabaseFixture.SampleNowUtc);
        var route = Assert.Single(await GetAsync("cs2", 5));

        Assert.Equal("/cs2/items/ak-47-redline/", route.PagePath);
        Assert.Equal((100m, 120m, 8m), (route.BuyPrice, route.SellPrice, route.Profit));
        Assert.NotEqual(route.BuyConnectorName, route.SellConnectorName);
        Assert.Empty(await GetAsync("cs2", 6));
        Assert.Empty(await GetAsync("unknown", 1));
    }

    [Fact]
    public async Task Expired_prices_make_no_route()
    {
        await SetPricesAsync(offer: 100m, order: 120m, quantity: 5, DatabaseFixture.SampleNowUtc.AddDays(-30));

        Assert.Empty(await GetAsync("cs2", 1));
    }

    /// <summary>Leaves two displayed markets with a price for one item: one sells, the other buys.</summary>
    private async Task SetPricesAsync(decimal offer, decimal order, int quantity, DateTime seenAtUtc)
    {
        await using var context = fixture.CreateContext();
        var variant = await context.Set<Domain.Catalogue.Item>().Where(item => item.Slug == "ak-47-redline").Select(item => item.DefaultVariantIdentifier!.Value).SingleAsync();
        var markets = await context.Set<Marketplace>().Where(market => market.IsDisplayed).OrderBy(market => market.Identifier).Select(market => market.Identifier).Take(2).ToListAsync();
        await context.Set<MarketplaceListingSummary>().ExecuteDeleteAsync();
        context.AddRange(
            new MarketplaceListingSummary { VariantIdentifier = variant, MarketplaceIdentifier = markets[0], LowestPrice = offer, Quantity = quantity, LastChangedAtUtc = seenAtUtc, LastSeenAtUtc = seenAtUtc },
            new MarketplaceListingSummary { VariantIdentifier = variant, MarketplaceIdentifier = markets[1], LowestPrice = order * 2, Quantity = 1, HighestBuyOrderPrice = order, LastChangedAtUtc = seenAtUtc, LastSeenAtUtc = seenAtUtc });
        await context.SaveChangesAsync();
    }

    private async Task<IReadOnlyList<TradeRouteReadModel>> GetAsync(string gameSlug, int minimumQuantity)
    {
        await using var provider = fixture.CreateServiceProvider(services => services.AddTradeRouteQuery(fixture.SampleConfiguration));
        return await provider.GetRequiredService<ITradeRouteQuery>().GetBestAsync(gameSlug, Tax, minimumQuantity, 7, CancellationToken.None);
    }
}
