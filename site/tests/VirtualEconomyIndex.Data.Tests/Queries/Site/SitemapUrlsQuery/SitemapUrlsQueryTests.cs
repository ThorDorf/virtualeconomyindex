using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using VirtualEconomyIndex.Data.Context;
using VirtualEconomyIndex.Data.Queries.Site;
using VirtualEconomyIndex.Domain.Site;
using VirtualEconomyIndex.Testing;

namespace VirtualEconomyIndex.Data.Tests.Queries.Site;

[Collection(DatabaseCollection.Name)]
[Trait("Category", "Integration")]
public sealed class SitemapUrlsQueryTests
{
    private const string CohortFileName = "items-cohort-1-1.xml";

    private const string SitemapUrlsStatement =
        "SELECT url_path FROM page_index_states WHERE state = 'Indexable' AND sitemap_file_name = 'items-cohort-1-1.xml'";

    private readonly DatabaseFixture fixture;

    public SitemapUrlsQueryTests(DatabaseFixture fixture)
    {
        this.fixture = fixture;
    }

    [Fact]
    public async Task FoundCohortFileListsItsTwentyUrlsInPathOrder()
    {
        await using var provider = CreateProvider();
        await using var scope = provider.CreateAsyncScope();
        var query = scope.ServiceProvider.GetRequiredService<ISitemapUrlsQuery>();

        var result = await query.GetAsync(CohortFileName, CancellationToken.None);

        Assert.NotNull(result);
        Assert.Equal(CohortFileName, result.FileName);
        Assert.Equal(20, result.Urls.Count);
        var paths = result.Urls.Select(url => url.Path).ToList();
        Assert.Equal(paths.OrderBy(path => path, StringComparer.Ordinal), paths);
        Assert.All(paths, path =>
        {
            Assert.StartsWith("/", path, StringComparison.Ordinal);
            Assert.EndsWith("/", path, StringComparison.Ordinal);
        });
    }

    [Fact]
    public async Task UrlsCarryTheirContentChangeTime()
    {
        await using var provider = CreateProvider();
        await using var scope = provider.CreateAsyncScope();
        var query = scope.ServiceProvider.GetRequiredService<ISitemapUrlsQuery>();

        var result = await query.GetAsync(CohortFileName, CancellationToken.None);

        Assert.NotNull(result);
        Assert.All(result.Urls, url => Assert.Equal(DateTimeKind.Utc, url.LastModifiedUtc.Kind));
        Assert.Equal(new DateTime(2026, 12, 31, 12, 0, 0, DateTimeKind.Utc), result.Urls.Max(url => url.LastModifiedUtc));
    }

    [Fact]
    public async Task NoIndexPageIsLeftOut()
    {
        try
        {
            await SetFirstCohortPageStateAsync(IndexState.NoIndex);

            await using var freshProvider = CreateProvider();
            await using var freshScope = freshProvider.CreateAsyncScope();
            var query = freshScope.ServiceProvider.GetRequiredService<ISitemapUrlsQuery>();

            var result = await query.GetAsync(CohortFileName, CancellationToken.None);

            Assert.NotNull(result);
            Assert.Equal(19, result.Urls.Count);
        }
        finally
        {
            await fixture.ResetAsync();
        }
    }

    [Fact]
    public async Task HiddenPageIsLeftOut()
    {
        try
        {
            await SetFirstCohortPageStateAsync(IndexState.Hidden);

            await using var freshProvider = CreateProvider();
            await using var freshScope = freshProvider.CreateAsyncScope();
            var query = freshScope.ServiceProvider.GetRequiredService<ISitemapUrlsQuery>();

            var result = await query.GetAsync(CohortFileName, CancellationToken.None);

            Assert.NotNull(result);
            Assert.Equal(19, result.Urls.Count);
        }
        finally
        {
            await fixture.ResetAsync();
        }
    }

    [Fact]
    public async Task UnknownFileNameGivesNull()
    {
        await using var provider = CreateProvider();
        await using var scope = provider.CreateAsyncScope();
        var query = scope.ServiceProvider.GetRequiredService<ISitemapUrlsQuery>();

        var result = await query.GetAsync("no-such-file.xml", CancellationToken.None);

        Assert.Null(result);
    }

    [Fact]
    public async Task UsesAtMostOneStatement()
    {
        await using var provider = CreateProvider();
        await using var scope = provider.CreateAsyncScope();
        var query = scope.ServiceProvider.GetRequiredService<ISitemapUrlsQuery>();
        fixture.StatementCounter.Reset();

        await query.GetAsync(CohortFileName, CancellationToken.None);

        Assert.True(fixture.StatementCounter.Count <= 1, $"Expected at most 1 statement, ran {fixture.StatementCounter.Count}.");
    }

    [Fact]
    public async Task StatementUsesTheStateAndSitemapFileIndex()
    {
        await using var provider = CreateProvider();
        await using var scope = provider.CreateAsyncScope();
        var context = scope.ServiceProvider.GetRequiredService<VirtualEconomyIndexDbContext>();

        await ExplainAssert.CanUseIndexAsync(
            context,
            SitemapUrlsStatement,
            "page_index_states",
            "ix_page_index_states_state_sitemap_file_name");
    }

    private async Task SetFirstCohortPageStateAsync(IndexState state)
    {
        await using var provider = CreateProvider();
        await using var scope = provider.CreateAsyncScope();
        var context = scope.ServiceProvider.GetRequiredService<VirtualEconomyIndexDbContext>();
        var page = await context.Set<PageIndexState>().FirstAsync(pageState => pageState.SitemapFileName == CohortFileName);
        page.State = state;
        await context.SaveChangesAsync();
    }

    private ServiceProvider CreateProvider()
    {
        return fixture.CreateServiceProvider(services => services.AddSitemapUrlsQuery(fixture.SampleConfiguration));
    }
}
