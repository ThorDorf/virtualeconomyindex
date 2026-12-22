using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using VirtualEconomyIndex.Data.Queries.Catalogue;
using VirtualEconomyIndex.Domain.Catalogue;
using VirtualEconomyIndex.Domain.Site;
using VirtualEconomyIndex.Testing;

namespace VirtualEconomyIndex.Data.Tests.Queries.Catalogue;

[Collection(DatabaseCollection.Name)]
[Trait("Category", "Integration")]
public sealed class AllItemsPageQueryTests
{
    private const string GameSlug = "cs2";

    private readonly DatabaseFixture fixture;

    public AllItemsPageQueryTests(DatabaseFixture fixture)
    {
        this.fixture = fixture;
    }

    [Fact]
    public async Task FirstPageListsIndexableItemsInNameOrder()
    {
        await using var provider = CreateProvider();
        var page = await provider.GetRequiredService<IAllItemsPageQuery>().GetAsync(GameSlug, 1, CancellationToken.None);

        Assert.NotNull(page);
        Assert.Equal(GameSlug, page.Game.Slug);
        Assert.Equal(1, page.PageNumber);
        Assert.Equal(1, page.PageCount);

        var expectedNames = await IndexableItemNamesAsync();
        Assert.Equal(expectedNames.Count, page.TotalCount);
        Assert.Equal(expectedNames.Count, page.Items.Count);

        Assert.Equal(expectedNames, page.Items.Select(item => item.Name).ToList());

        Assert.Contains(page.Items, item => item.UrlPath == "/cs2/items/ak-47-redline/");
        Assert.DoesNotContain(page.Items, item => item.UrlPath == "/cs2/items/sticker-crown-foil/");
    }

    [Fact]
    public async Task PageBeyondTheLastPageIsNull()
    {
        await using var provider = CreateProvider();
        var page = await provider.GetRequiredService<IAllItemsPageQuery>().GetAsync(GameSlug, 2, CancellationToken.None);

        Assert.Null(page);
    }

    [Fact]
    public async Task UnknownGameIsNull()
    {
        await using var provider = CreateProvider();
        var page = await provider.GetRequiredService<IAllItemsPageQuery>().GetAsync("no-such-game", 1, CancellationToken.None);

        Assert.Null(page);
    }

    [Fact]
    public async Task UncachedReadStaysWithinThreeStatementsAndCachedReadRunsNone()
    {
        await using var provider = CreateProvider();
        var query = provider.GetRequiredService<IAllItemsPageQuery>();

        fixture.StatementCounter.Reset();
        var uncached = await query.GetAsync(GameSlug, 1, CancellationToken.None);
        var uncachedCount = fixture.StatementCounter.Count;

        fixture.StatementCounter.Reset();
        var cached = await query.GetAsync(GameSlug, 1, CancellationToken.None);

        Assert.NotNull(uncached);
        Assert.NotNull(cached);
        Assert.True(uncachedCount <= 3, $"The uncached read ran {uncachedCount} statements.");
        Assert.Equal(uncached.Items, cached.Items);
        Assert.Equal(uncached.TotalCount, cached.TotalCount);
        Assert.Equal(0, fixture.StatementCounter.Count);
    }

    [Fact]
    public async Task IndexableItemLookupUsesThePageIndexStateIndex()
    {
        await using var context = fixture.CreateContext();

        await ExplainAssert.CanUseIndexAsync(
            context,
            "SELECT entity_identifier FROM page_index_states WHERE page_type = 'Item' AND entity_identifier = 1",
            "page_index_states",
            "ix_page_index_states_page_type_entity_identifier");
    }

    [Fact]
    public async Task QueryResolvesAfterRegistration()
    {
        await using var provider = CreateProvider();
        await using var scope = provider.CreateAsyncScope();

        Assert.IsType<AllItemsPageQuery>(scope.ServiceProvider.GetRequiredService<IAllItemsPageQuery>());
    }

    private async Task<List<string>> IndexableItemNamesAsync()
    {
        await using var context = fixture.CreateContext();

        return await (
                from state in context.Set<PageIndexState>().AsNoTracking()
                join item in context.Set<Item>().AsNoTracking() on state.EntityIdentifier equals (int?)item.Identifier
                join game in context.Set<Game>().AsNoTracking() on state.GameIdentifier equals game.Identifier
                where game.Slug == GameSlug && state.PageType == PageType.Item && state.State == IndexState.Indexable
                orderby item.Name.Replace("★ ", string.Empty), item.Identifier
                select item.Name)
            .ToListAsync();
    }

    private ServiceProvider CreateProvider() =>
        fixture.CreateServiceProvider(services => services.AddAllItemsPageQuery(fixture.SampleConfiguration));
}
