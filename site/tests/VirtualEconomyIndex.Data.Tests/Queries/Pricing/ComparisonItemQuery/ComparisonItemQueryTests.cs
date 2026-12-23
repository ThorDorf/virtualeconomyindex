using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using VirtualEconomyIndex.Data.Queries.Pricing;
using VirtualEconomyIndex.Domain.Catalogue;
using VirtualEconomyIndex.Domain.Pricing;
using VirtualEconomyIndex.Domain.Site;
using VirtualEconomyIndex.Testing;

namespace VirtualEconomyIndex.Data.Tests.Queries.Pricing.ComparisonItemQuery;

[Collection(DatabaseCollection.Name)]
[Trait("Category", "Integration")]
public sealed class ComparisonItemQueryTests(DatabaseFixture fixture) : IAsyncLifetime
{
    private const string RedlineSlug = "ak-47-redline";

    public Task InitializeAsync() => fixture.ResetAsync();

    public Task DisposeAsync() => fixture.ResetAsync();

    [Fact]
    public async Task FindsTheDefaultVariantOfAnItemWithOneStatement()
    {
        await using var context = fixture.CreateContext();
        var item = await context.Set<Item>().Where(row => row.Slug == RedlineSlug)
            .Select(row => new { row.Identifier, row.GameIdentifier, row.Name, row.DefaultVariantIdentifier }).SingleAsync();
        await using var provider = fixture.CreateServiceProvider(services => services.AddComparisonItemQuery(fixture.SampleConfiguration));
        var query = provider.GetRequiredService<IComparisonItemQuery>();

        fixture.StatementCounter.Reset();
        var found = await query.GetAsync(item.GameIdentifier, RedlineSlug, CancellationToken.None);
        await query.GetAsync(item.GameIdentifier, RedlineSlug, CancellationToken.None);

        Assert.Equal(1, fixture.StatementCounter.Count);
        Assert.NotNull(found);
        Assert.Equal((item.Name, item.DefaultVariantIdentifier, true), (found.Name, found.VariantIdentifier, found.IsPageServed));
        Assert.Null(await query.GetAsync(item.GameIdentifier, "no-such-item", CancellationToken.None));
        Assert.Null(await query.GetAsync(999, RedlineSlug, CancellationToken.None));
    }

    [Fact]
    public async Task OnlyItemsWithAnOldEnoughDayAreReturnedInTheOrderAsked()
    {
        await using var context = fixture.CreateContext();
        var today = DateOnly.FromDateTime(DatabaseFixture.SampleNowUtc);
        var items = await context.Set<Item>()
            .Where(item => context.Set<ReferencePrice>().Any(price => price.VariantIdentifier == item.DefaultVariantIdentifier)
                && context.Set<ReferencePriceDaily>().Any(day => day.VariantIdentifier == item.DefaultVariantIdentifier && day.PriceDate <= today.AddDays(-5) && day.ClosePrice > 0m))
            .OrderBy(item => item.Slug)
            .Select(item => new { item.Slug, item.GameIdentifier, item.DefaultVariantIdentifier })
            .Take(2)
            .ToListAsync();
        var slugs = new[] { items[1].Slug, "no-such-item", items[0].Slug };
        await using var provider = fixture.CreateServiceProvider(services => services.AddComparisonItemQuery(fixture.SampleConfiguration));
        var query = provider.GetRequiredService<IComparisonItemQuery>();

        fixture.StatementCounter.Reset();
        var found = await query.GetWithHistoryAsync(items[0].GameIdentifier, slugs, today.AddDays(-5), CancellationToken.None);

        Assert.Equal(1, fixture.StatementCounter.Count);
        Assert.Equal([items[1].Slug, items[0].Slug], found.Select(item => item.Slug));
        Assert.Empty(await query.GetWithHistoryAsync(items[0].GameIdentifier, slugs, today.AddYears(-9), CancellationToken.None));
        Assert.Empty(await query.GetWithHistoryAsync(items[0].GameIdentifier, [], today, CancellationToken.None));
    }

    [Fact]
    public async Task AnItemWithoutACurrentPriceIsNotFoundAndAHiddenPageIsNotServed()
    {
        await using var context = fixture.CreateContext();
        var item = await context.Set<Item>().Where(row => row.Slug == RedlineSlug)
            .Select(row => new { row.Identifier, row.GameIdentifier, row.Name, row.DefaultVariantIdentifier }).SingleAsync();
        await context.Set<PageIndexState>().Where(state => state.PageType == PageType.Item && state.EntityIdentifier == item.Identifier)
            .ExecuteUpdateAsync(setters => setters.SetProperty(state => state.State, IndexState.Hidden));

        Assert.False((await GetAsync(item.GameIdentifier))!.IsPageServed);

        await context.Set<ReferencePrice>().Where(price => price.VariantIdentifier == item.DefaultVariantIdentifier).ExecuteDeleteAsync();

        Assert.Null(await GetAsync(item.GameIdentifier));
    }

    private async Task<ComparisonItemReadModel?> GetAsync(short gameIdentifier)
    {
        await using var provider = fixture.CreateServiceProvider(services => services.AddComparisonItemQuery(fixture.SampleConfiguration));
        return await provider.GetRequiredService<IComparisonItemQuery>().GetAsync(gameIdentifier, RedlineSlug, CancellationToken.None);
    }
}
