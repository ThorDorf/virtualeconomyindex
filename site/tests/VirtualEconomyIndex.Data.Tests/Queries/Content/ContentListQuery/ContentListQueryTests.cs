using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using VirtualEconomyIndex.Data.Context;
using VirtualEconomyIndex.Data.Queries;
using VirtualEconomyIndex.Data.Queries.Content;
using VirtualEconomyIndex.Domain.Site;
using VirtualEconomyIndex.Testing;

namespace VirtualEconomyIndex.Data.Tests.Queries.Content;

[Collection(DatabaseCollection.Name)]
[Trait("Category", "Integration")]
public sealed class ContentListQueryTests : IAsyncLifetime
{
    private const string NewerArticlePath = "/learn/what-is-float-value/";
    private const string OlderArticlePath = "/learn/how-cs2-skin-prices-work/";
    private const string UpdatePath = "/cs2/updates/kilowatt-case-release/";

    private readonly DatabaseFixture fixture;

    public ContentListQueryTests(DatabaseFixture fixture)
    {
        this.fixture = fixture;
    }

    public Task InitializeAsync()
    {
        return Task.CompletedTask;
    }

    public async Task DisposeAsync()
    {
        await fixture.ResetAsync();
    }

    [Fact]
    public async Task ArticleReturnsTwoEntriesNewestFirst()
    {
        var list = await GetAsync(ContentType.Article, new PagedRequest(1, 10));

        Assert.Equal(ContentType.Article, list.ContentType);
        Assert.Equal(2, list.TotalCount);
        Assert.Equal(2, list.Pages.Count);
        Assert.Equal(NewerArticlePath, list.Pages[0].UrlPath);
        Assert.Equal(OlderArticlePath, list.Pages[1].UrlPath);
        Assert.Equal("What is float value?", list.Pages[0].Title);
        Assert.NotNull(list.Pages[0].PublishedOn);
        Assert.True(list.Pages[0].PublishedOn > list.Pages[1].PublishedOn);
        Assert.Null(list.Pages[0].GameSlug);
        Assert.Null(list.Pages[0].AuthorSlug);
        Assert.False(string.IsNullOrWhiteSpace(list.Pages[0].Description));
    }

    [Fact]
    public async Task SecondPageOfSizeOneReturnsTheOlderArticle()
    {
        var list = await GetAsync(ContentType.Article, new PagedRequest(2, 1));

        Assert.Equal(2, list.TotalCount);
        var entry = Assert.Single(list.Pages);
        Assert.Equal(OlderArticlePath, entry.UrlPath);
    }

    [Fact]
    public async Task ContentTypeWithoutPagesReturnsEmptyList()
    {
        var list = await GetAsync(ContentType.Legal, new PagedRequest(1, 10));

        Assert.Equal(ContentType.Legal, list.ContentType);
        Assert.Empty(list.Pages);
        Assert.Equal(0, list.TotalCount);
    }

    [Fact]
    public async Task PageBeyondTheLastReturnsEmptyPageWithTotalCount()
    {
        var list = await GetAsync(ContentType.Article, new PagedRequest(3, 1));

        Assert.Empty(list.Pages);
        Assert.Equal(2, list.TotalCount);
    }

    [Fact]
    public async Task DraftPageIsExcluded()
    {
        // The seeded update is published (not a draft) and belongs to game cs2.
        var updates = await GetAsync(ContentType.Update, new PagedRequest(1, 10));
        Assert.Equal(1, updates.TotalCount);
        var update = Assert.Single(updates.Pages);
        Assert.Equal(UpdatePath, update.UrlPath);
        Assert.Equal("cs2", update.GameSlug);

        // Marking the update as a draft removes it from the list.
        await using (var setupProvider = fixture.CreateServiceProvider(services => services.AddContentListQuery(fixture.SampleConfiguration)))
        await using (var scope = setupProvider.CreateAsyncScope())
        {
            var context = scope.ServiceProvider.GetRequiredService<VirtualEconomyIndexDbContext>();
            await context.Set<ContentPage>()
                .Where(candidate => candidate.UrlPath == UpdatePath)
                .ExecuteUpdateAsync(setters => setters.SetProperty(candidate => candidate.IsDraft, true));
        }

        var afterDraft = await GetAsync(ContentType.Update, new PagedRequest(1, 10));

        Assert.Equal(0, afterDraft.TotalCount);
        Assert.Empty(afterDraft.Pages);
    }

    [Fact]
    public async Task EachListUsesAtMostTwoStatements()
    {
        foreach (var contentType in new[] { ContentType.Article, ContentType.Legal, ContentType.Update })
        {
            // A new provider has an empty cache, so the query really runs.
            await using var provider = fixture.CreateServiceProvider(services => services.AddContentListQuery(fixture.SampleConfiguration));
            var query = provider.GetRequiredService<IContentListQuery>();

            fixture.StatementCounter.Reset();
            await query.GetAsync(contentType, new PagedRequest(1, 10), CancellationToken.None);

            Assert.True(fixture.StatementCounter.Count <= 2, $"{contentType} used {fixture.StatementCounter.Count} statements.");
        }
    }

    private async Task<ContentListReadModel> GetAsync(ContentType contentType, PagedRequest page)
    {
        // A new provider has an empty cache, so the query really runs.
        await using var provider = fixture.CreateServiceProvider(services => services.AddContentListQuery(fixture.SampleConfiguration));
        var query = provider.GetRequiredService<IContentListQuery>();

        return await query.GetAsync(contentType, page, CancellationToken.None);
    }
}
