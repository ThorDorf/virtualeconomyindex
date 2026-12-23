using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using VirtualEconomyIndex.Data.Queries.Catalogue;
using VirtualEconomyIndex.Domain.Pricing;
using VirtualEconomyIndex.Domain.SourceHistory;
using VirtualEconomyIndex.Testing;

namespace VirtualEconomyIndex.Data.Tests.Queries.Catalogue.CategoryShowpieceQuery;

[Collection(DatabaseCollection.Name)]
[Trait("Category", "Integration")]
public sealed class CategoryShowpieceQueryTests(DatabaseFixture fixture) : IAsyncLifetime
{
    private const int TradedDays = 20;

    public async Task InitializeAsync() => await fixture.ResetAsync();

    public async Task DisposeAsync() => await fixture.ResetAsync();

    [Fact]
    public async Task Every_top_level_category_has_its_dearest_item()
    {
        var showpieces = await GetAsync("cs2", null);

        Assert.True(showpieces.Count > 1);
        Assert.Equal(showpieces.Count, showpieces.Select(showpiece => showpiece.CategoryPath).Distinct().Count());
        Assert.All(showpieces, showpiece => Assert.DoesNotContain('/', showpiece.CategoryPath));
        Assert.Equal(showpieces.Select(showpiece => showpiece.Price).OrderDescending(), showpieces.Select(showpiece => showpiece.Price));
        Assert.Empty(await GetAsync("unknown", null));
    }

    [Fact]
    public async Task With_trades_a_joke_offer_and_an_item_nobody_buys_are_left_out()
    {
        Assert.Empty(await GetAsync("cs2", TradedDays));

        // Traded on enough days at half the offer: a price. At a tenth of the offer: a joke.
        await AddTradesAsync("ak-47-redline", 0.5m, TradedDays);
        Assert.Equal("/cs2/items/ak-47-redline/", Assert.Single(await GetAsync("cs2", TradedDays)).PagePath);
        Assert.Empty(await GetAsync("cs2", TradedDays + 1));

        await AddTradesAsync("ak-47-redline", 0.1m, TradedDays);
        Assert.Empty(await GetAsync("cs2", TradedDays));
    }

    private async Task AddTradesAsync(string slug, decimal shareOfPrice, int days)
    {
        await using var context = fixture.CreateContext();
        var variant = await context.Set<Domain.Catalogue.Item>().Where(item => item.Slug == slug).Select(item => item.DefaultVariantIdentifier!.Value).SingleAsync();
        var price = (await context.Set<ReferencePrice>().SingleAsync(row => row.VariantIdentifier == variant)).Price!.Value;
        await context.Set<SourcePriceDaily>().Where(daily => daily.VariantIdentifier == variant).ExecuteDeleteAsync();
        for (var day = 1; day <= days; day++)
        {
            context.Add(new SourcePriceDaily
            {
                VariantIdentifier = variant,
                SourceName = "Trades",
                PriceDate = DateOnly.FromDateTime(DatabaseFixture.SampleNowUtc).AddDays(-day),
                PriceKind = SourcePriceKind.MedianSale,
                PriceAmount = price * shareOfPrice,
                CurrencyCode = "USD",
                Volume = 1,
                ImportedAtUtc = DatabaseFixture.SampleNowUtc,
            });
        }

        await context.SaveChangesAsync();
    }

    private async Task<IReadOnlyList<CategoryShowpieceReadModel>> GetAsync(string gameSlug, int? minimumTradedDays)
    {
        await using var provider = fixture.CreateServiceProvider(services => services.AddCategoryShowpieceQuery(fixture.SampleConfiguration));
        return await provider.GetRequiredService<ICategoryShowpieceQuery>().GetAsync(gameSlug, minimumTradedDays, CancellationToken.None);
    }
}
