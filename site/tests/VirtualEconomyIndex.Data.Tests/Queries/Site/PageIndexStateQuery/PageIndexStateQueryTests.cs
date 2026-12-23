using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using VirtualEconomyIndex.Data.Context;
using VirtualEconomyIndex.Data.Queries.Site;
using VirtualEconomyIndex.Domain.Site;
using VirtualEconomyIndex.Testing;

namespace VirtualEconomyIndex.Data.Tests.Queries.Site;

[Collection(DatabaseCollection.Name)]
[Trait("Category", "Integration")]
public sealed class PageIndexStateQueryTests
{
    private const string IndexablePath = "/cs2/items/ak-47-redline/";
    private const string NoIndexPath = "/cs2/items/sticker-crown-foil/";
    private const string HiddenPath = "/cs2/items/charm-lil-ava/";

    private readonly DatabaseFixture fixture;

    public PageIndexStateQueryTests(DatabaseFixture fixture)
    {
        this.fixture = fixture;
    }

    [Fact]
    public async Task IndexableItemIsInOpenCohortOne()
    {
        await using var provider = fixture.CreateServiceProvider(services => services.AddPageIndexStateQuery(fixture.SampleConfiguration));
        var query = provider.GetRequiredService<IPageIndexStateQuery>();

        var state = await query.GetAsync(IndexablePath, CancellationToken.None);

        Assert.NotNull(state);
        Assert.Equal(IndexablePath, state.UrlPath);
        Assert.Equal(PageType.Item, state.PageType);
        Assert.Equal(IndexState.Indexable, state.State);
        Assert.True(state.PassesDataQuality);
        Assert.Equal((short)1, state.CohortNumber);
        Assert.Equal(ReleaseCohortStatus.Open, state.CohortStatus);
        Assert.NotNull(state.ReleasedAtUtc);
        Assert.False(state.IsPruned);
        Assert.Equal("items-cohort-1-1.xml", state.SitemapFileName);
    }

    [Fact]
    public async Task NoIndexPageHasNoCohort()
    {
        await using var provider = fixture.CreateServiceProvider(services => services.AddPageIndexStateQuery(fixture.SampleConfiguration));
        var query = provider.GetRequiredService<IPageIndexStateQuery>();

        var state = await query.GetAsync(NoIndexPath, CancellationToken.None);

        Assert.NotNull(state);
        Assert.Equal(IndexState.NoIndex, state.State);
        Assert.False(state.PassesDataQuality);
        Assert.Null(state.CohortNumber);
        Assert.Null(state.CohortStatus);
        Assert.Null(state.ReleasedAtUtc);
        Assert.Null(state.SitemapFileName);
    }

    [Fact]
    public async Task HiddenPageIsHidden()
    {
        await using var provider = fixture.CreateServiceProvider(services => services.AddPageIndexStateQuery(fixture.SampleConfiguration));
        var query = provider.GetRequiredService<IPageIndexStateQuery>();

        var state = await query.GetAsync(HiddenPath, CancellationToken.None);

        Assert.NotNull(state);
        Assert.Equal(IndexState.Hidden, state.State);
    }

    [Fact]
    public async Task UnknownPathReturnsNull()
    {
        await using var provider = fixture.CreateServiceProvider(services => services.AddPageIndexStateQuery(fixture.SampleConfiguration));
        var query = provider.GetRequiredService<IPageIndexStateQuery>();

        Assert.Null(await query.GetAsync("/nothing/", CancellationToken.None));
    }

    [Fact]
    public async Task EachLookupUsesAtMostOneStatement()
    {
        foreach (var path in new[] { IndexablePath, NoIndexPath, HiddenPath })
        {
            // A new provider has an empty cache, so the query really runs.
            await using var provider = fixture.CreateServiceProvider(services => services.AddPageIndexStateQuery(fixture.SampleConfiguration));
            var query = provider.GetRequiredService<IPageIndexStateQuery>();

            fixture.StatementCounter.Reset();
            await query.GetAsync(path, CancellationToken.None);

            Assert.True(fixture.StatementCounter.Count <= 1, $"{path} used {fixture.StatementCounter.Count} statements.");
        }
    }

    [Fact]
    public async Task ListPagesAreReadTogether()
    {
        await using var provider = fixture.CreateServiceProvider(services => services.AddPageIndexStateQuery(fixture.SampleConfiguration));
        await using var scope = provider.CreateAsyncScope();
        var paths = await scope.ServiceProvider.GetRequiredService<VirtualEconomyIndexDbContext>().Set<PageIndexState>()
            .Where(state => state.PageType == PageType.ItemList || state.PageType == PageType.Marketplace || state.PageType == PageType.Index)
            .Select(state => state.UrlPath)
            .ToListAsync();
        Assert.True(paths.Count > 1);
        var query = provider.GetRequiredService<IPageIndexStateQuery>();

        fixture.StatementCounter.Reset();
        foreach (var path in paths)
        {
            Assert.Equal(path, (await query.GetAsync(path, CancellationToken.None))!.UrlPath);
        }

        Assert.Equal(1, fixture.StatementCounter.Count);
    }

    [Fact]
    public async Task LookupUsesTheUniqueUrlPathIndex()
    {
        await using var provider = fixture.CreateServiceProvider(services => services.AddPageIndexStateQuery(fixture.SampleConfiguration));
        await using var scope = provider.CreateAsyncScope();
        var context = scope.ServiceProvider.GetRequiredService<VirtualEconomyIndexDbContext>();

        await ExplainAssert.CanUseIndexAsync(
            context,
            "SELECT * FROM page_index_states WHERE url_path = '/cs2/items/ak-47-redline/'",
            "page_index_states",
            "uq_page_index_states_url_path");
    }
}
