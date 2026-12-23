using System.Net;
using System.Xml.Linq;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using VirtualEconomyIndex.Data.Context;
using VirtualEconomyIndex.Data.Seeding;
using VirtualEconomyIndex.Domain.Site;
using VirtualEconomyIndex.Testing;
using VirtualEconomyIndex.Web.Seo.Sitemaps;
using VirtualEconomyIndex.Web.Tests.Hosting;

namespace VirtualEconomyIndex.Web.Tests.Seo.Sitemaps.ProgrammaticPages;

/// <summary>The programmatic sitemap files of the sample data set, served by the one Web host in MySQL 8.4 (SEO-013).</summary>
[Trait("Category", "Integration")]
public sealed class ProgrammaticPagesSitemapIntegrationTests : IAsyncLifetime, IDisposable
{
    private static readonly XNamespace Sitemap = SitemapXmlWriter.SitemapNamespace;

    private static readonly DateTime SampleNowUtc = new(2027, 1, 1, 12, 0, 0, DateTimeKind.Utc);

    private string databaseConnectionString = string.Empty;

    private HostingWebApplicationFactory? factory;

    public async Task InitializeAsync()
    {
        databaseConnectionString = await TestMySqlServer.CreateDatabaseAsync("programmatic_sitemap_integration_tests");
        factory = new HostingWebApplicationFactory(
            databaseConnectionString,
            new Dictionary<string, string?> { ["Database:MigrateAtStart"] = "true" });

        // Creating the client starts the host, which applies the migrations; then the sample data set is loaded.
        using var warmUp = factory.CreateClient();
        await using var scope = factory.Services.CreateAsyncScope();
        await scope.ServiceProvider.GetRequiredService<SampleDataSeeder>().SeedAsync(SampleNowUtc, CancellationToken.None);
    }

    public async Task DisposeAsync()
    {
        await TestMySqlServer.DropDatabaseAsync(databaseConnectionString);
    }

    public void Dispose()
    {
        factory?.Dispose();
    }

    [Fact]
    public async Task The_index_lists_the_cohort_file_and_every_listed_url_answers_200()
    {
        using var client = factory!.CreateClient();

        var index = XDocument.Parse(await client.GetStringAsync("/sitemap.xml"));
        var fileLocations = index.Descendants(Sitemap + "loc").Select(element => new Uri(element.Value)).ToList();
        Assert.Contains(fileLocations, location => location.AbsolutePath == "/sitemaps/items-cohort-1-1.xml");

        var listedPaths = new List<string>();
        foreach (var fileLocation in fileLocations)
        {
            var file = XDocument.Parse(await client.GetStringAsync(fileLocation.AbsolutePath));
            listedPaths.AddRange(file.Descendants(Sitemap + "loc").Select(element => new Uri(element.Value).AbsolutePath));
        }

        Assert.NotEmpty(listedPaths);
        foreach (var path in listedPaths)
        {
            // Item pages exist in this release and must answer 200. Case, collection and list pages are listed from the
            // sample data before their page tasks ship; they must not fail on the server, but may answer 404 until then.
            var response = await client.GetAsync(path);
            Assert.True(response.StatusCode < HttpStatusCode.InternalServerError, $"{path} answered {(int)response.StatusCode}.");
            if (path.StartsWith("/cs2/items/", StringComparison.Ordinal))
            {
                Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            }
        }
    }

    [Fact]
    public async Task The_sample_indexable_pages_are_listed_once_and_no_noindex_or_hidden_page_is_listed()
    {
        using var client = factory!.CreateClient();
        await using var scope = factory!.Services.CreateAsyncScope();
        var context = scope.ServiceProvider.GetRequiredService<VirtualEconomyIndexDbContext>();

        var indexablePaths = (await context.Set<PageIndexState>()
            .Where(state => state.State == IndexState.Indexable && state.SitemapFileName != null)
            .Select(state => state.UrlPath)
            .ToListAsync())
            .ToHashSet(StringComparer.Ordinal);
        var excludedPaths = (await context.Set<PageIndexState>()
            .Where(state => state.State != IndexState.Indexable)
            .Select(state => state.UrlPath)
            .ToListAsync())
            .ToHashSet(StringComparer.Ordinal);
        Assert.Equal(27, indexablePaths.Count);

        var index = XDocument.Parse(await client.GetStringAsync("/sitemap.xml"));
        var listedPaths = new List<string>();
        foreach (var fileLocation in index.Descendants(Sitemap + "loc").Select(element => new Uri(element.Value)))
        {
            var file = XDocument.Parse(await client.GetStringAsync(fileLocation.AbsolutePath));
            listedPaths.AddRange(file.Descendants(Sitemap + "loc").Select(element => new Uri(element.Value).AbsolutePath));
        }

        Assert.Equal(listedPaths.Distinct(StringComparer.Ordinal).Count(), listedPaths.Count);
        var missingPaths = indexablePaths.Where(path => !listedPaths.Contains(path)).ToList();
        Assert.True(missingPaths.Count == 0, $"Missing: {string.Join(", ", missingPaths)}; listed {listedPaths.Count}, indexable {indexablePaths.Count}");
        Assert.DoesNotContain(listedPaths, excludedPaths.Contains);
    }

    /// <summary>The assignment job names the file of published company and legal pages static-1.</summary>
    [Fact]
    public async Task Pages_without_a_row_stay_listed_when_the_assignment_job_uses_the_static_file_name()
    {
        await using (var scope = factory!.Services.CreateAsyncScope())
        {
            var context = scope.ServiceProvider.GetRequiredService<VirtualEconomyIndexDbContext>();
            await context.Set<PageIndexState>()
                .Where(state => state.State == IndexState.Indexable && state.SitemapFileName != null)
                .ExecuteUpdateAsync(update => update.SetProperty(state => state.SitemapFileName, "static-1"));
        }

        using var client = factory!.CreateClient();
        var index = XDocument.Parse(await client.GetStringAsync("/sitemap.xml"));
        var filePaths = index.Descendants(Sitemap + "loc").Select(element => new Uri(element.Value).AbsolutePath).ToList();
        Assert.Contains("/sitemaps/static-1.xml", filePaths);

        var pages = XDocument.Parse(await client.GetStringAsync("/sitemaps/pages-1.xml"));
        Assert.Contains("/", pages.Descendants(Sitemap + "loc").Select(element => new Uri(element.Value).AbsolutePath));
    }
}
