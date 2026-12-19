using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using VirtualEconomyIndex.Data.Context;
using VirtualEconomyIndex.Data.Queries.Content;
using VirtualEconomyIndex.Domain.Site;
using VirtualEconomyIndex.Testing;

namespace VirtualEconomyIndex.Data.Tests.Queries.Content;

[Collection(DatabaseCollection.Name)]
[Trait("Category", "Integration")]
public sealed class ContentPageQueryTests : IAsyncLifetime
{
    private const string ArticlePath = "/learn/how-cs2-skin-prices-work/";
    private const string GamePath = "/cs2/updates/kilowatt-case-release/";

    private readonly DatabaseFixture fixture;

    public ContentPageQueryTests(DatabaseFixture fixture)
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
    public async Task SeededArticleReturnsItsTitleAndSourcePath()
    {
        await using var provider = fixture.CreateServiceProvider(services => services.AddContentPageQuery(fixture.SampleConfiguration));
        var query = provider.GetRequiredService<IContentPageQuery>();

        var page = await query.GetAsync(ArticlePath, CancellationToken.None);

        Assert.NotNull(page);
        Assert.Equal(ArticlePath, page.UrlPath);
        Assert.Equal("How CS2 skin prices work", page.Title);
        Assert.Equal("content/learn/how-cs2-skin-prices-work.md", page.SourcePath);
        Assert.Equal(ContentType.Article, page.ContentType);
        Assert.Null(page.GameSlug);
        Assert.Null(page.RelatedEntityType);
        Assert.NotNull(page.PublishedOn);
        Assert.Equal(64, page.ContentHash.Length);
    }

    [Fact]
    public async Task GameSpecificPageReturnsItsGameSlug()
    {
        await using var provider = fixture.CreateServiceProvider(services => services.AddContentPageQuery(fixture.SampleConfiguration));
        var query = provider.GetRequiredService<IContentPageQuery>();

        var page = await query.GetAsync(GamePath, CancellationToken.None);

        Assert.NotNull(page);
        Assert.Equal(ContentType.Update, page.ContentType);
        Assert.Equal("cs2", page.GameSlug);
    }

    [Fact]
    public async Task PathWithoutTrailingSlashReturnsNull()
    {
        await using var provider = fixture.CreateServiceProvider(services => services.AddContentPageQuery(fixture.SampleConfiguration));
        var query = provider.GetRequiredService<IContentPageQuery>();

        Assert.Null(await query.GetAsync("/learn/how-cs2-skin-prices-work", CancellationToken.None));
    }

    [Fact]
    public async Task UnknownPathReturnsNull()
    {
        await using var provider = fixture.CreateServiceProvider(services => services.AddContentPageQuery(fixture.SampleConfiguration));
        var query = provider.GetRequiredService<IContentPageQuery>();

        Assert.Null(await query.GetAsync("/learn/nothing-here/", CancellationToken.None));
    }

    [Fact]
    public async Task DraftPageReturnsNull()
    {
        // The update runs in the database: the provider cannot load a DATE column into DateOnly as an entity either.
        await using (var setupProvider = fixture.CreateServiceProvider(services => services.AddContentPageQuery(fixture.SampleConfiguration)))
        await using (var scope = setupProvider.CreateAsyncScope())
        {
            var context = scope.ServiceProvider.GetRequiredService<VirtualEconomyIndexDbContext>();
            await context.Set<ContentPage>()
                .Where(candidate => candidate.UrlPath == ArticlePath)
                .ExecuteUpdateAsync(setters => setters.SetProperty(candidate => candidate.IsDraft, true));
        }

        // A new provider has an empty cache, so the query really runs.
        await using var provider = fixture.CreateServiceProvider(services => services.AddContentPageQuery(fixture.SampleConfiguration));
        var query = provider.GetRequiredService<IContentPageQuery>();

        Assert.Null(await query.GetAsync(ArticlePath, CancellationToken.None));
    }

    [Fact]
    public async Task EachLookupUsesAtMostOneStatement()
    {
        foreach (var path in new[] { ArticlePath, GamePath, "/learn/nothing-here/" })
        {
            // A new provider has an empty cache, so the query really runs.
            await using var provider = fixture.CreateServiceProvider(services => services.AddContentPageQuery(fixture.SampleConfiguration));
            var query = provider.GetRequiredService<IContentPageQuery>();

            fixture.StatementCounter.Reset();
            await query.GetAsync(path, CancellationToken.None);

            Assert.True(fixture.StatementCounter.Count <= 1, $"{path} used {fixture.StatementCounter.Count} statements.");
        }
    }

    [Fact]
    public async Task LookupUsesTheUniqueUrlPathIndex()
    {
        await using var provider = fixture.CreateServiceProvider(services => services.AddContentPageQuery(fixture.SampleConfiguration));
        await using var scope = provider.CreateAsyncScope();
        var context = scope.ServiceProvider.GetRequiredService<VirtualEconomyIndexDbContext>();

        await ExplainAssert.CanUseIndexAsync(
            context,
            "SELECT * FROM content_pages WHERE url_path = '/learn/how-cs2-skin-prices-work/'",
            "content_pages",
            "uq_content_pages_url_path");
    }
}
