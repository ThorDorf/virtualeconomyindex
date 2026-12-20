using System.Net;
using AngleSharp.Html.Parser;
using Microsoft.AspNetCore.Html;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using MySqlConnector;
using VirtualEconomyIndex.Web.Components.Layout;
using VirtualEconomyIndex.Web.Seo;
using VirtualEconomyIndex.Web.Seo.Metadata;
using VirtualEconomyIndex.Testing;
using VirtualEconomyIndex.Web.Tests.Hosting;
using VirtualEconomyIndex.Web.Tests.Pages.Support;

namespace VirtualEconomyIndex.Web.Tests.Pages.Methodology.Pages;

/// <summary>
/// <c>/methodology/</c> and <c>/methodology/{metric}/</c> against the sample database, with the content files of a temporary
/// content folder (WEB-012 step 5). The rows of <c>content_pages</c> are copies of the sample methodology row.
/// </summary>
[Collection(DatabaseCollection.Name)]
[Trait("Category", "Integration")]
public sealed class MethodologyPagesIntegrationTests : IClassFixture<MethodologyPagesIntegrationTests.ResetAfterClass>, IAsyncLifetime, IDisposable
{
    private const string ReferencePricePath = "/methodology/reference-price/";
    private const string WithoutChangeLogPath = "/methodology/lowest-ask/";

    private readonly DatabaseFixture fixture;
    private readonly string contentRoot = Path.Combine(Path.GetTempPath(), "methodology-pages-" + Guid.NewGuid().ToString("N"));

    public MethodologyPagesIntegrationTests(DatabaseFixture fixture, ResetAfterClass resetAfterClass)
    {
        this.fixture = fixture;
        resetAfterClass.Fixture = fixture;
    }

    public async Task InitializeAsync()
    {
        await fixture.ResetAsync();
        Write("index.md", File("Methodology", "index", "hub", string.Empty, "Start here.\n\n## Metrics\n\n- [Reference price](/methodology/reference-price/): the median.\n"));
        Write(
            "reference-price.md",
            File(
                "Reference price: methodology",
                "reference-price",
                "reference-price",
                "changelog:\n  - date: 2026-12-19\n    change: \"Raised the outlier factor.\"\nrelated-terms: [lowest-ask]\n",
                "The reference price is the median.\n\n## Formula\n\nMedian of the lowest asks.\n"));
        Write("lowest-ask.md", File("Lowest ask: methodology", "lowest-ask", "lowest-ask", string.Empty, "The lowest ask.\n\n## Formula\n\nThe minimum.\n"));
        await InsertRowAsync("/methodology/", "content/methodology/index.md", "Methodology");
        await InsertRowAsync(ReferencePricePath, "content/methodology/reference-price.md", "Reference price: methodology");
        await InsertRowAsync(WithoutChangeLogPath, "content/methodology/lowest-ask.md", "Lowest ask: methodology");
    }

    public Task DisposeAsync() => Task.CompletedTask;

    public void Dispose()
    {
        if (Directory.Exists(contentRoot))
        {
            Directory.Delete(contentRoot, recursive: true);
        }
    }

    [Fact]
    public async Task The_metric_page_is_a_public_page_with_the_formula_the_change_log_and_the_related_links()
    {
        using var host = CreateHost();
        using var client = host.Factory.CreateClient();

        using var response = await client.GetAsync(new Uri(ReferencePricePath, UriKind.Relative));
        var html = await response.Content.ReadAsStringAsync();

        PublicPageAssertions.AssertPublicPage(response, html, ReferencePricePath, "index, follow, max-image-preview:large", "public");
        var document = new HtmlParser().ParseDocument(html);
        Assert.Equal("How reference price is calculated", document.QuerySelector("h1")!.TextContent.Trim());
        Assert.Contains("How Reference price Is Calculated - Methodology", document.Title, StringComparison.Ordinal);
        Assert.Contains(document.QuerySelectorAll("h2"), heading => heading.TextContent.Trim() == "Formula");
        var rows = document.QuerySelectorAll("#methodology-change-log-heading ~ div table tbody tr");
        Assert.Single(rows);
        Assert.Contains("Raised the outlier factor.", rows[0].TextContent, StringComparison.Ordinal);
        Assert.Contains(document.QuerySelectorAll("a"), link => link.GetAttribute("href") == "/glossary/lowest-ask/");
        Assert.Contains("Last updated", document.QuerySelector(".page-header")!.TextContent, StringComparison.Ordinal);
        Assert.Contains("Article", html, StringComparison.Ordinal);
        Assert.Equal("article", document.QuerySelector("meta[property='og:type']")?.GetAttribute("content"));
    }

    [Fact]
    public async Task A_metric_page_without_a_change_log_has_no_change_log_table()
    {
        using var host = CreateHost();
        using var client = host.Factory.CreateClient();

        using var response = await client.GetAsync(new Uri(WithoutChangeLogPath, UriKind.Relative));
        var document = new HtmlParser().ParseDocument(await response.Content.ReadAsStringAsync());

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Empty(document.QuerySelectorAll("table"));
        Assert.Null(document.QuerySelector("#methodology-change-log-heading"));
    }

    [Fact]
    public async Task The_hub_is_a_public_page_that_links_to_the_metric_page()
    {
        using var host = CreateHost();
        using var client = host.Factory.CreateClient();

        using var response = await client.GetAsync(new Uri("/methodology/", UriKind.Relative));
        var html = await response.Content.ReadAsStringAsync();

        PublicPageAssertions.AssertPublicPage(response, html, "/methodology/", "index, follow, max-image-preview:large", "public");
        var document = new HtmlParser().ParseDocument(html);
        Assert.Equal("Methodology", document.QuerySelector("h1")!.TextContent.Trim());
        Assert.Contains(document.QuerySelectorAll("main a"), link => link.GetAttribute("href") == ReferencePricePath);
    }

    [Theory]
    [InlineData("/methodology/no-such-metric/")]
    [InlineData("/methodology/index/")]
    public async Task An_unknown_metric_is_a_404(string path)
    {
        using var host = CreateHost();
        using var client = host.Factory.CreateClient();

        using var response = await client.GetAsync(new Uri(path, UriKind.Relative));

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    private static string File(string title, string slug, string metric, string extraFrontMatter, string body) =>
        "---\n"
        + $"title: \"{title}\"\n"
        + $"slug: {slug}\n"
        + "description: \"How the metric of a Counter-Strike 2 item is calculated: the inputs, the formula, the edge cases and a worked example with every step.\"\n"
        + "type: methodology\n"
        + "status: published\n"
        + "game: cs2\n"
        + "author: editorial-team\n"
        + "published: 2026-12-18\n"
        + "updated: 2026-12-19\n"
        + $"metric: {metric}\n"
        + extraFrontMatter
        + "---\n\n"
        + body;

    private void Write(string fileName, string text)
    {
        var directory = Path.Combine(contentRoot, "methodology");
        Directory.CreateDirectory(directory);
        System.IO.File.WriteAllText(Path.Combine(directory, fileName), text);
    }

    private HostHolder CreateHost() => new(new HostingWebApplicationFactory(
        fixture.ConnectionString,
        new Dictionary<string, string?> { ["Content:RootDirectory"] = contentRoot }));

    private async Task InsertRowAsync(string urlPath, string sourcePath, string title)
    {
        await using var connection = new MySqlConnection(fixture.ConnectionString);
        await connection.OpenAsync();
        await using var command = connection.CreateCommand();
        command.CommandText =
            "INSERT INTO content_pages (created_at_utc, content_type, source_path, url_path, title, description, author_slug, game_identifier, "
            + "related_entity_type, related_entity_identifier, published_on, updated_on, is_draft, content_hash) "
            + "SELECT created_at_utc, content_type, @sourcePath, @urlPath, @title, description, author_slug, game_identifier, NULL, NULL, "
            + "published_on, updated_on, 0, SHA2(@sourcePath, 256) FROM content_pages WHERE url_path = '/methodology/cs2-100/'";
        command.Parameters.AddWithValue("@sourcePath", sourcePath);
        command.Parameters.AddWithValue("@urlPath", urlPath);
        command.Parameters.AddWithValue("@title", title);
        await command.ExecuteNonQueryAsync();
    }

    /// <summary>Disposes the factory with the client of a test.</summary>
    private sealed class HostHolder(HostingWebApplicationFactory baseFactory) : IDisposable
    {
        private readonly WebApplicationFactory<Program> factory = baseFactory.WithWebHostBuilder(builder =>
            builder.ConfigureTestServices(services => services.Replace(ServiceDescriptor.Scoped<IPageHeadRenderer, SeoPageHeadRenderer>())));

        public WebApplicationFactory<Program> Factory => factory;

        public void Dispose()
        {
            factory.Dispose();
            baseFactory.Dispose();
        }
    }

    /// <summary>
    /// Prints the head the way <c>&lt;seo-head /&gt;</c> will once DES-075 replaces the layout's default head renderer: every
    /// head contributor of workstream SEO, in order, for the metadata of the page model.
    /// </summary>
    private sealed class SeoPageHeadRenderer(IEnumerable<ISeoHeadContributor> contributors) : IPageHeadRenderer
    {
        public ValueTask<IHtmlContent> RenderAsync(ViewContext viewContext, CancellationToken cancellationToken)
        {
            // The error pages of DES-071 (re-executed for a 404) are not public pages and have no metadata to print.
            if (viewContext.ViewData.Model is not PublicPageModel page)
            {
                return ValueTask.FromResult<IHtmlContent>(HtmlString.Empty);
            }

            var metadata = page.Metadata;
            var content = new HtmlContentBuilder();
            foreach (var contributor in contributors.OrderBy(contributor => contributor.Order))
            {
                contributor.Contribute(metadata, viewContext.HttpContext, content);
            }

            return ValueTask.FromResult<IHtmlContent>(content);
        }
    }

    /// <summary>Loads the sample data again when the class has finished, so the next class sees it unchanged.</summary>
    public sealed class ResetAfterClass : IAsyncLifetime
    {
        public DatabaseFixture? Fixture { get; set; }

        public Task InitializeAsync() => Task.CompletedTask;

        public async Task DisposeAsync()
        {
            if (Fixture is not null)
            {
                await Fixture.ResetAsync();
            }
        }
    }
}
