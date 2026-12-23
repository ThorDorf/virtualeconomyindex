using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Data.Context;
using VirtualEconomyIndex.Domain.Catalogue;
using VirtualEconomyIndex.Domain.Site;
using VirtualEconomyIndex.Testing;
using VirtualEconomyIndex.Worker.CacheInvalidation;
using VirtualEconomyIndex.Worker.Jobs.ContentMetadataImportJob;
using VirtualEconomyIndex.Worker.Scheduling;

namespace VirtualEconomyIndex.Worker.Tests.Jobs.ContentMetadataImportJob;

/// <summary>ING-046 rule 13 tests on a temporary directory and <see cref="DatabaseFixture"/>.</summary>
[Collection(DatabaseCollection.Name)]
[Trait("Category", "Integration")]
public sealed class ContentMetadataImportJobIntegrationTests : IClassFixture<ContentMetadataImportJobDatabaseReset>, IAsyncLifetime, IDisposable
{
    private const string Prefix = "ing046-";

    private readonly DatabaseFixture fixture;
    private readonly string directory = Path.Combine(Path.GetTempPath(), "ing046-" + Guid.NewGuid().ToString("N"));

    public ContentMetadataImportJobIntegrationTests(DatabaseFixture fixture, ContentMetadataImportJobDatabaseReset reset)
    {
        this.fixture = fixture;
        reset.Fixture = fixture;
        Directory.CreateDirectory(directory);
    }

    public async Task InitializeAsync()
    {
        // Rows of the previous test of this class are removed; the sample rows stay.
        await using var provider = fixture.CreateServiceProvider(_ => { });
        var database = provider.GetRequiredService<VirtualEconomyIndexDbContext>();
        await database.Set<GameUpdate>().Where(update => update.Slug.StartsWith(Prefix)).ExecuteDeleteAsync();
        await database.Set<PageIndexState>().Where(state => state.UrlPath.Contains(Prefix)).ExecuteDeleteAsync();
        await database.Set<ContentPage>().Where(page => page.UrlPath.Contains(Prefix)).ExecuteDeleteAsync();
    }

    public Task DisposeAsync() => Task.CompletedTask;

    public void Dispose()
    {
        if (Directory.Exists(directory))
        {
            Directory.Delete(directory, recursive: true);
        }
    }

    [Fact]
    public async Task OneFilePerTypeBecomesOneRowWithTheMappedAddress()
    {
        Write("articles/a.md", File("article", "a"));
        Write("articles/g.md", File("guide", "g"));
        Write("glossary/t.md", File("glossary", "t"));
        Write("methodology/m.md", File("methodology", "m"));
        Write("marketplaces/p.md", File("marketplace", "p"));
        Write("updates/u.md", File("update", "u", "cs2"));
        Write("statistics/s.md", File("statistics", "s", "cs2"));
        Write("authors/w.md", File("author", "w"));
        Write("legal/l.md", File("legal", "l"));
        Write("tools/x.md", File("tool", "x"));

        var result = await RunAsync();

        Assert.Equal(9, result.ProcessedCount);
        var pages = await PagesAsync();
        Assert.Equal(
            ["/authors/ing046-w/", "/cs2/updates/ing046-u/", "/glossary/ing046-t/", "/learn/ing046-a/", "/learn/ing046-g/", "/legal/ing046-l/", "/marketplaces/ing046-p/", "/methodology/ing046-m/", "/statistics/ing046-s/"],
            pages.Select(page => page.UrlPath).Order(StringComparer.Ordinal).ToList());
        Assert.Equal("Marketplace", pages.Single(page => page.ContentType == ContentType.MarketplaceProfile).RelatedEntityType);

        var states = await StatesAsync();
        Assert.DoesNotContain(states, state => state.UrlPath == "/marketplaces/ing046-p/");
        Assert.Equal(PageType.Update, states.Single(state => state.UrlPath == "/cs2/updates/ing046-u/").PageType);
        Assert.Equal(PageType.Statistics, states.Single(state => state.UrlPath == "/statistics/ing046-s/").PageType);
        Assert.Equal(PageType.Content, states.Single(state => state.UrlPath == "/learn/ing046-a/").PageType);
        Assert.All(states, state =>
        {
            Assert.Equal(IndexState.Indexable, state.State);
            Assert.True(state.PassesDataQuality);
            Assert.Null(state.CohortIdentifier);
        });
    }

    [Fact]
    public async Task ASecondRunOverUnchangedFilesWritesNothing()
    {
        Write("articles/a.md", File("article", "a"));
        Write("updates/u.md", File("update", "u", "cs2"));
        await RunAsync();
        var pagesBefore = await PagesAsync();
        var statesBefore = await StatesAsync();
        var eventsBefore = await EventCountAsync();

        var second = await RunAsync();

        Assert.Equal(0, second.ProcessedCount);
        Assert.Contains("2 unchanged", second.Summary);
        Assert.Equal(pagesBefore.Select(Snapshot), (await PagesAsync()).Select(Snapshot));
        Assert.Equal(statesBefore.Select(state => (state.UrlPath, state.ContentChangedAtUtc, state.State)), (await StatesAsync()).Select(state => (state.UrlPath, state.ContentChangedAtUtc, state.State)));
        Assert.Equal(eventsBefore, await EventCountAsync());
    }

    [Fact]
    public async Task ADraftIsHidden()
    {
        Write("articles/d.md", File("article", "d", status: "draft"));

        await RunAsync();

        var page = Assert.Single(await PagesAsync());
        Assert.True(page.IsDraft);
        Assert.Equal(IndexState.Hidden, Assert.Single(await StatesAsync()).State);
    }

    [Fact]
    public async Task APageThatMovedIsHiddenAtItsFormerAddress()
    {
        Write("articles/a.md", File("article", "a"));
        await RunAsync();
        var formerPath = Assert.Single(await StatesAsync()).UrlPath;
        Write("articles/a.md", File("article", "moved"));

        await RunAsync();

        var states = await StatesAsync();
        Assert.Equal(2, states.Count);
        Assert.Equal(IndexState.Hidden, states.Single(state => state.UrlPath == formerPath).State);
        Assert.Equal(IndexState.Indexable, states.Single(state => state.UrlPath != formerPath).State);
    }

    [Fact]
    public async Task InvalidFrontMatterKeepsTheOldRow()
    {
        Write("articles/a.md", File("article", "a"));
        await RunAsync();
        Write("articles/a.md", "---\ntitle: Broken\ntype: nonsense\n---\nBody\n");

        var result = await RunAsync();

        Assert.Equal(1, result.FailedCount);
        var page = Assert.Single(await PagesAsync());
        Assert.Equal("A title", page.Title);
        Assert.Equal(ContentType.Article, page.ContentType);
    }

    [Fact]
    public async Task ADuplicateAddressIsInvalidAndTheFirstFileKeepsIt()
    {
        Write("articles/a.md", File("article", "dup"));
        Write("articles/b.md", File("guide", "dup"));

        var result = await RunAsync();

        Assert.Equal(1, result.FailedCount);
        var page = Assert.Single(await PagesAsync());
        Assert.Equal("content/articles/a.md", page.SourcePath);
    }

    [Fact]
    public async Task AChangedFileUpdatesTheRowAndAVanishedFileKeepsIt()
    {
        Write("articles/a.md", File("article", "a"));
        Write("articles/b.md", File("article", "b"));
        await RunAsync();
        System.IO.File.Delete(Path.Combine(directory, "articles/b.md"));
        Write("articles/a.md", File("article", "a", title: "New title"));

        var result = await RunAsync();

        Assert.Equal(1, result.ProcessedCount);
        Assert.DoesNotContain(" 0 vanished", result.Summary);
        var pages = await PagesAsync();
        Assert.Equal(2, pages.Count);
        Assert.Equal("New title", pages.Single(page => page.SourcePath == "content/articles/a.md").Title);
    }

    [Fact]
    public async Task AnUpdatePageWhoseSlugEqualsAGameUpdateLinksIt()
    {
        var gameUpdateIdentifier = await AddGameUpdateAsync(Prefix + "u");
        Write("updates/u.md", File("update", "u", "cs2"));

        var result = await RunAsync();

        Assert.Contains("1 update pages linked", result.Summary);
        await using var provider = fixture.CreateServiceProvider(_ => { });
        var database = provider.GetRequiredService<VirtualEconomyIndexDbContext>();
        var gameUpdate = await database.Set<GameUpdate>().AsNoTracking().SingleAsync(update => update.Identifier == gameUpdateIdentifier);
        var page = (await PagesAsync()).Single();
        Assert.Equal(page.Identifier, gameUpdate.ContentPageIdentifier);
        Assert.Equal(GameUpdateStatus.Published, gameUpdate.Status);
        Assert.Equal(gameUpdateIdentifier, Assert.Single(await StatesAsync()).EntityIdentifier);

        var second = await RunAsync();
        Assert.Contains("0 update pages linked", second.Summary);
    }

    private static (int Identifier, string SourcePath, string UrlPath, string Title, string ContentHash, bool IsDraft) Snapshot(StoredPage page) => (page.Identifier, page.SourcePath, page.UrlPath, page.Title, page.ContentHash, page.IsDraft);

    private sealed record StoredPage(int Identifier, string SourcePath, string UrlPath, string Title, string ContentHash, bool IsDraft, ContentType ContentType, string? RelatedEntityType);

    private static string File(string type, string slug, string? game = null, string status = "published", string title = "A title")
    {
        var gameLine = game is null ? "game: all" : $"game: {game}";
        return $"---\ntitle: {title}\nslug: {Prefix}{slug}\ndescription: A description of the page.\ntype: {type}\nstatus: {status}\n{gameLine}\nauthor: editorial-team\npublished: 2026-12-01\nupdated: 2026-12-02\n---\nThe body is never stored.\n";
    }

    private void Write(string relativePath, string content)
    {
        var path = Path.Combine(directory, relativePath);
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        System.IO.File.WriteAllText(path, content);
    }

    private async Task<JobStepResult> RunAsync()
    {
        await using var provider = fixture.CreateServiceProvider(services => services.AddCacheInvalidationEventWriter());
        await using var scope = provider.CreateAsyncScope();
        var job = new VirtualEconomyIndex.Worker.Jobs.ContentMetadataImportJob.ContentMetadataImportJob(
            scope.ServiceProvider.GetRequiredService<VirtualEconomyIndexDbContext>(),
            scope.ServiceProvider.GetRequiredService<ICacheInvalidationEventWriter>(),
            Options.Create(new ContentMetadataImportJobOptions { Directory = directory }),
            fixture.TimeProvider,
            NullLogger<VirtualEconomyIndex.Worker.Jobs.ContentMetadataImportJob.ContentMetadataImportJob>.Instance);
        var now = fixture.TimeProvider.GetUtcNow().UtcDateTime;
        var context = new JobStepContext(1, now, now.AddSeconds(45), now, null, null);
        return await job.RunStepAsync(context, CancellationToken.None);
    }

    private async Task<List<StoredPage>> PagesAsync()
    {
        await using var provider = fixture.CreateServiceProvider(_ => { });
        return await provider.GetRequiredService<VirtualEconomyIndexDbContext>().Set<ContentPage>().AsNoTracking()
            .Where(page => page.SourcePath.StartsWith("content/") && page.UrlPath.Contains(Prefix))
            .Select(page => new StoredPage(page.Identifier, page.SourcePath, page.UrlPath, page.Title, page.ContentHash, page.IsDraft, page.ContentType, page.RelatedEntityType))
            .ToListAsync();
    }

    private async Task<List<PageIndexState>> StatesAsync()
    {
        await using var provider = fixture.CreateServiceProvider(_ => { });
        return await provider.GetRequiredService<VirtualEconomyIndexDbContext>().Set<PageIndexState>().AsNoTracking()
            .Where(state => state.UrlPath.Contains(Prefix))
            .ToListAsync();
    }

    private async Task<int> EventCountAsync()
    {
        await using var provider = fixture.CreateServiceProvider(_ => { });
        return await provider.GetRequiredService<VirtualEconomyIndexDbContext>().Set<CacheInvalidationEvent>().CountAsync();
    }

    private async Task<int> AddGameUpdateAsync(string slug)
    {
        await using var provider = fixture.CreateServiceProvider(_ => { });
        var database = provider.GetRequiredService<VirtualEconomyIndexDbContext>();
        var game = await database.Set<Game>().SingleAsync(candidate => candidate.Slug == "cs2");
        var update = new GameUpdate
        {
            CreatedAtUtc = DatabaseFixture.SampleNowUtc,
            GameIdentifier = game.Identifier,
            UpdateType = GameUpdateType.ContainerRelease,
            SourceName = GameUpdateSourceName.CatalogueImport,
            SourceKey = "ing046-test",
            Title = "Test update",
            Slug = slug,
            PublishedAtUtc = DatabaseFixture.SampleNowUtc,
            DetectedAtUtc = DatabaseFixture.SampleNowUtc,
            Status = GameUpdateStatus.Detected,
        };
        database.Set<GameUpdate>().Add(update);
        await database.SaveChangesAsync();
        return update.Identifier;
    }
}
