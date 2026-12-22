using System.Net;
using AngleSharp.Html.Parser;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using MySqlConnector;
using VirtualEconomyIndex.Testing;
using VirtualEconomyIndex.Web.Tests.Hosting;

namespace VirtualEconomyIndex.Web.Tests.Layout;

/// <summary>
/// Every internal link of the header, the navigation drawer, the footer and the 404 page answers in a host configured as
/// production is (owner report 2026-12-20: every header and footer link answered 404 on the live site). The host runs in
/// the Production environment with <c>Content:ShowDrafts</c> false against the sample database, with a stored, non-draft
/// row for each page the layout can link to, so only the status of the content file decides.
/// </summary>
[Collection(DatabaseCollection.Name)]
[Trait("Category", "Integration")]
public sealed class LayoutLinksIntegrationTests : IAsyncLifetime, IDisposable
{
    /// <summary>The content pages the layout can link to, with the files they are read from.</summary>
    private static readonly (string UrlPath, string SourcePath)[] LinkedContentPages =
    [
        ("/about/", "content/pages/about.md"),
        ("/contact/", "content/pages/contact.md"),
        ("/legal/privacy/", "content/legal/privacy.md"),
        ("/legal/terms/", "content/legal/terms.md"),
        ("/legal/cookies/", "content/legal/cookies.md"),
        ("/legal/affiliate-disclosure/", "content/legal/affiliate-disclosure.md"),
        ("/legal/accessibility/", "content/legal/accessibility.md"),
        ("/methodology/", "content/methodology/index.md"),
        ("/methodology/data-sources/", "content/methodology/data-sources.md"),
    ];

    /// <summary>The pages whose layout is checked: the home page and the 404 page.</summary>
    private static readonly string[] CheckedPages = ["/", "/this-page-does-not-exist/"];

    private const string LayoutLinkSelector =
        "header.site-header a[href], dialog.navigation-drawer a[href], footer.site-footer a[href], .error-page__links a[href]";

    private const string PublishedAboutText = """
        ---
        title: "About Virtual Economy Index"
        slug: "about"
        description: "Virtual Economy Index is an independent price index for virtual items. It sells nothing, owns no marketplace and says where every figure comes from."
        type: page
        status: published
        game: all
        author: editorial-team
        reviewer: "Reviewer Name"
        reviewed: 2026-12-18
        published: 2026-12-18
        updated: 2026-12-18
        machine-assisted: false
        ---

        Virtual Economy Index is an independent index of prices for virtual items.

        """;

    private readonly DatabaseFixture fixture;
    private readonly string temporaryRoot = Path.Combine(Path.GetTempPath(), "layout-links-" + Guid.NewGuid().ToString("N"));

    public LayoutLinksIntegrationTests(DatabaseFixture fixture)
    {
        this.fixture = fixture;
    }

    public async Task InitializeAsync()
    {
        await fixture.ResetAsync();
        await InsertLinkedPageRowsAsync();
    }

    public Task DisposeAsync() => fixture.ResetAsync();

    public void Dispose()
    {
        if (Directory.Exists(temporaryRoot))
        {
            Directory.Delete(temporaryRoot, recursive: true);
        }
    }

    [Fact]
    public async Task With_the_repository_content_no_layout_link_answers_404()
    {
        using var host = new ProductionHost(fixture.ConnectionString, Path.Combine(RepositoryRoot(), "content"));
        using var client = host.CreateClient();

        var paths = await LayoutLinkPathsAsync(client);

        Assert.Contains("/", paths);
        Assert.DoesNotContain("/account/sign-in/", paths);
        await AssertNoneAnswers404Async(client, paths);
    }

    [Fact]
    public async Task A_published_page_is_linked_and_answers_while_the_draft_pages_stay_unlinked()
    {
        var contentRoot = Path.Combine(temporaryRoot, "content");
        Directory.CreateDirectory(Path.Combine(contentRoot, "pages"));
        await File.WriteAllTextAsync(Path.Combine(contentRoot, "pages", "about.md"), PublishedAboutText);
        await File.WriteAllTextAsync(
            Path.Combine(contentRoot, "pages", "contact.md"),
            PublishedAboutText.Replace("status: published", "status: draft", StringComparison.Ordinal));
        using var host = new ProductionHost(fixture.ConnectionString, contentRoot);
        using var client = host.CreateClient();

        var paths = await LayoutLinkPathsAsync(client);

        Assert.Contains("/about/", paths);
        Assert.DoesNotContain("/contact/", paths);
        await AssertNoneAnswers404Async(client, paths);
        using var about = await client.GetAsync(new Uri("/about/", UriKind.Relative));
        Assert.Equal(HttpStatusCode.OK, about.StatusCode);
    }

    private static async Task<HashSet<string>> LayoutLinkPathsAsync(HttpClient client)
    {
        var paths = new HashSet<string>(StringComparer.Ordinal);
        var parser = new HtmlParser();
        foreach (var page in CheckedPages)
        {
            using var response = await client.GetAsync(new Uri(page, UriKind.Relative));
            var document = await parser.ParseDocumentAsync(await response.Content.ReadAsStringAsync());
            Assert.NotNull(document.QuerySelector("header.site-header"));
            Assert.NotNull(document.QuerySelector("footer.site-footer"));
            foreach (var link in document.QuerySelectorAll(LayoutLinkSelector))
            {
                var href = link.GetAttribute("href")!;
                if (href.StartsWith('/') && !href.StartsWith("//", StringComparison.Ordinal))
                {
                    paths.Add(href.Split('#')[0]);
                }
            }
        }

        return paths;
    }

    private static async Task AssertNoneAnswers404Async(HttpClient client, IEnumerable<string> paths)
    {
        var dead = new List<string>();
        foreach (var path in paths)
        {
            using var response = await client.GetAsync(new Uri(path, UriKind.Relative));
            if (response.StatusCode == HttpStatusCode.NotFound)
            {
                dead.Add(path);
            }
        }

        Assert.True(dead.Count == 0, "Layout links that answer 404: " + string.Join(", ", dead));
    }

    private async Task InsertLinkedPageRowsAsync()
    {
        const string Statement =
            "INSERT IGNORE INTO content_pages (created_at_utc, content_type, source_path, url_path, title, description, author_slug, game_identifier, related_entity_type, related_entity_identifier, published_on, updated_on, is_draft, content_hash) "
            + "VALUES (@now, 'Legal', @sourcePath, @urlPath, @urlPath, 'A description.', 'editorial-team', NULL, NULL, NULL, '2026-12-18', '2026-12-18', 0, @hash)";
        await using var connection = new MySqlConnection(fixture.ConnectionString);
        await connection.OpenAsync();
        foreach (var (urlPath, sourcePath) in LinkedContentPages)
        {
            await using var command = connection.CreateCommand();
#pragma warning disable CA2100 // The statement is a literal; values go through parameters.
            command.CommandText = Statement;
#pragma warning restore CA2100
            command.Parameters.AddWithValue("@now", DatabaseFixture.SampleNowUtc);
            command.Parameters.AddWithValue("@sourcePath", sourcePath);
            command.Parameters.AddWithValue("@urlPath", urlPath);
            command.Parameters.AddWithValue("@hash", Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(urlPath))).ToLowerInvariant());
            await command.ExecuteNonQueryAsync();
        }
    }

    private static string RepositoryRoot()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null && !File.Exists(Path.Combine(directory.FullName, "site", "VirtualEconomyIndex.slnx")))
        {
            directory = directory.Parent;
        }

        return directory?.FullName ?? throw new InvalidOperationException("The repository root was not found.");
    }

    /// <summary>The Web host in the Production environment with drafts hidden and the given content folder.</summary>
    private sealed class ProductionHost : IDisposable
    {
        private readonly HostingWebApplicationFactory baseFactory;
        private readonly WebApplicationFactory<Program> factory;

        public ProductionHost(string connectionString, string contentRoot)
        {
            baseFactory = new HostingWebApplicationFactory(connectionString, new Dictionary<string, string?>
            {
                ["Content:RootDirectory"] = contentRoot,
                ["Content:ShowDrafts"] = "false",
            });
            factory = baseFactory.WithWebHostBuilder(builder => builder.UseEnvironment(Microsoft.Extensions.Hosting.Environments.Production));
        }

        public HttpClient CreateClient() =>
            factory.CreateClient(new WebApplicationFactoryClientOptions { HandleCookies = false, AllowAutoRedirect = false });

        public void Dispose()
        {
            factory.Dispose();
            baseFactory.Dispose();
        }
    }
}
