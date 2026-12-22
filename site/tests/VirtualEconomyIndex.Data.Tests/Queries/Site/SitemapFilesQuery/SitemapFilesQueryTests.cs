using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using VirtualEconomyIndex.Data.Context;
using VirtualEconomyIndex.Data.Queries.Site;
using VirtualEconomyIndex.Domain.Site;
using VirtualEconomyIndex.Testing;

namespace VirtualEconomyIndex.Data.Tests.Queries.Site;

[Collection(DatabaseCollection.Name)]
[Trait("Category", "Integration")]
public sealed class SitemapFilesQueryTests
{
    private const string CohortFileName = "items-cohort-1-1.xml";

    private const string SitemapFilesStatement =
        "SELECT sitemap_file_name, COUNT(*) FROM page_index_states WHERE state = 'Indexable' GROUP BY sitemap_file_name";

    private readonly DatabaseFixture fixture;

    public SitemapFilesQueryTests(DatabaseFixture fixture)
    {
        this.fixture = fixture;
    }

    [Fact]
    public async Task FoundCohortFileHasItsUrlCountAndNewestChange()
    {
        await using var provider = CreateProvider();
        await using var scope = provider.CreateAsyncScope();
        var query = scope.ServiceProvider.GetRequiredService<ISitemapFilesQuery>();

        var result = await query.GetAsync(CancellationToken.None);

        var file = Assert.Single(result.Files);
        Assert.Equal(CohortFileName, file.FileName);
        Assert.Equal(27, file.UrlCount);
        Assert.Equal(new DateTime(2026, 12, 31, 12, 0, 0, DateTimeKind.Utc), file.LastModifiedUtc);
    }

    [Fact]
    public async Task NoIndexPageIsLeftOutOfTheCount()
    {
        try
        {
            await using (var provider = CreateProvider())
            await using (var scope = provider.CreateAsyncScope())
            {
                var context = scope.ServiceProvider.GetRequiredService<VirtualEconomyIndexDbContext>();
                var page = await context.Set<PageIndexState>().FirstAsync(state => state.SitemapFileName == CohortFileName);
                page.State = IndexState.NoIndex;
                await context.SaveChangesAsync();
            }

            await using var freshProvider = CreateProvider();
            await using var freshScope = freshProvider.CreateAsyncScope();
            var query = freshScope.ServiceProvider.GetRequiredService<ISitemapFilesQuery>();

            var file = Assert.Single((await query.GetAsync(CancellationToken.None)).Files);
            Assert.Equal(26, file.UrlCount);
        }
        finally
        {
            await fixture.ResetAsync();
        }
    }

    [Fact]
    public async Task NoIndexablePagesGivesAnEmptyListNotNull()
    {
        try
        {
            await using (var provider = CreateProvider())
            await using (var scope = provider.CreateAsyncScope())
            {
                var context = scope.ServiceProvider.GetRequiredService<VirtualEconomyIndexDbContext>();
                await context.Set<PageIndexState>()
                    .Where(state => state.State == IndexState.Indexable)
                    .ExecuteUpdateAsync(setters => setters.SetProperty(state => state.State, IndexState.NoIndex));
            }

            await using var freshProvider = CreateProvider();
            await using var freshScope = freshProvider.CreateAsyncScope();
            var query = freshScope.ServiceProvider.GetRequiredService<ISitemapFilesQuery>();

            var result = await query.GetAsync(CancellationToken.None);

            Assert.NotNull(result);
            Assert.Empty(result.Files);
        }
        finally
        {
            await fixture.ResetAsync();
        }
    }

    [Fact]
    public async Task UsesAtMostOneStatement()
    {
        await using var provider = CreateProvider();
        await using var scope = provider.CreateAsyncScope();
        var query = scope.ServiceProvider.GetRequiredService<ISitemapFilesQuery>();
        fixture.StatementCounter.Reset();

        await query.GetAsync(CancellationToken.None);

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
            SitemapFilesStatement,
            "page_index_states",
            "ix_page_index_states_state_sitemap_file_name");
    }

    private ServiceProvider CreateProvider()
    {
        return fixture.CreateServiceProvider(services => services.AddSitemapFilesQuery(fixture.SampleConfiguration));
    }
}
