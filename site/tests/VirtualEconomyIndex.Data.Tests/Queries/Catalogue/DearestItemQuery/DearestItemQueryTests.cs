using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using VirtualEconomyIndex.Data.Queries.Catalogue;
using VirtualEconomyIndex.Domain.Catalogue;
using VirtualEconomyIndex.Domain.Pricing;
using VirtualEconomyIndex.Domain.Site;
using VirtualEconomyIndex.Testing;

namespace VirtualEconomyIndex.Data.Tests.Queries.Catalogue.DearestItemQuery;

[Collection(DatabaseCollection.Name)]
[Trait("Category", "Integration")]
public sealed class DearestItemQueryTests(DatabaseFixture fixture) : IAsyncLifetime
{
    private const string Redline = "ak-47-redline";

    public async Task InitializeAsync() => await fixture.ResetAsync();

    public async Task DisposeAsync() => await fixture.ResetAsync();

    [Fact]
    public async Task The_most_expensive_item_stands_for_its_category_and_the_one_above_until_its_page_is_hidden()
    {
        await using var context = fixture.CreateContext();
        var item = await context.Set<Item>().Where(candidate => candidate.Slug == Redline)
            .Select(candidate => new { candidate.Identifier, candidate.GameIdentifier, candidate.Name, candidate.DefaultVariantIdentifier })
            .SingleAsync();
        await context.Set<ReferencePrice>()
            .Where(price => price.VariantIdentifier == item.DefaultVariantIdentifier)
            .ExecuteUpdateAsync(update => update.SetProperty(price => price.Price, 99_999m));

        var dearest = await GetAsync(item.GameIdentifier);

        Assert.Equal(new DearestItemReadModel(item.Name, 99_999m), dearest["rifles/ak-47"]);
        Assert.Equal(dearest["rifles/ak-47"], dearest["rifles"]);

        await context.Set<PageIndexState>()
            .Where(state => state.PageType == PageType.Item && state.EntityIdentifier == item.Identifier)
            .ExecuteUpdateAsync(update => update.SetProperty(state => state.State, IndexState.Hidden));

        Assert.DoesNotContain(await GetAsync(item.GameIdentifier), entry => entry.Value.Name == item.Name);
    }

    [Fact]
    public async Task It_runs_one_statement_and_none_when_cached()
    {
        await using var provider = CreateProvider();
        var query = provider.GetRequiredService<IDearestItemQuery>();

        fixture.StatementCounter.Reset();
        Assert.NotEmpty(await query.GetAsync(1, CancellationToken.None));
        await query.GetAsync(1, CancellationToken.None);

        Assert.Equal(1, fixture.StatementCounter.Count);
    }

    private ServiceProvider CreateProvider() =>
        fixture.CreateServiceProvider(services => services.AddDearestItemQuery(fixture.SampleConfiguration));

    private async Task<IReadOnlyDictionary<string, DearestItemReadModel>> GetAsync(short gameIdentifier)
    {
        await using var provider = CreateProvider();
        return await provider.GetRequiredService<IDearestItemQuery>().GetAsync(gameIdentifier, CancellationToken.None);
    }
}
