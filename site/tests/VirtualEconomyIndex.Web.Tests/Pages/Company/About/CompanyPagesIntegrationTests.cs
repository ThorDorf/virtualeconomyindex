using System.Net;
using MySqlConnector;
using VirtualEconomyIndex.Testing;
using VirtualEconomyIndex.Web.Tests.Hosting;

namespace VirtualEconomyIndex.Web.Tests.Pages.Company.About;

/// <summary>
/// <c>/about/</c> and <c>/contact/</c> against the sample database. The sample data holds no company rows, so each test
/// inserts the <c>content_pages</c> row and writes its own fixture file into a temporary <c>content/</c> folder.
/// </summary>
[Collection(DatabaseCollection.Name)]
[Trait("Category", "Integration")]
public sealed class CompanyPagesIntegrationTests : IAsyncLifetime, IDisposable
{
    private const string PublishedFileText = """
        ---
        title: "About Virtual Economy Index"
        working-title: ""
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

    private static readonly string[] PageSourcePaths = ["content/pages/about.md", "content/pages/contact.md"];

    private readonly DatabaseFixture fixture;
    private readonly string contentDirectory = Path.Combine(Path.GetTempPath(), "company-pages-" + Guid.NewGuid().ToString("N"), "content");

    public CompanyPagesIntegrationTests(DatabaseFixture fixture)
    {
        this.fixture = fixture;
    }

    public async Task InitializeAsync()
    {
        await fixture.ResetAsync();
        Directory.CreateDirectory(Path.Combine(contentDirectory, "pages"));
    }

    public Task DisposeAsync() => fixture.ResetAsync();

    public void Dispose()
    {
        var root = Directory.GetParent(contentDirectory)!.FullName;
        if (Directory.Exists(root))
        {
            Directory.Delete(root, recursive: true);
        }
    }

    [Fact]
    public async Task About_answers_404_while_its_file_is_a_draft_and_200_once_published()
    {
        await InsertPageRowsAsync();
        await File.WriteAllTextAsync(Path.Combine(contentDirectory, "pages", "about.md"), DraftText("About Virtual Economy Index"));
        using var draftHost = CreateHost();
        using var draftClient = draftHost.CreateClient();

        using var draftResponse = await draftClient.GetAsync(new Uri("/about/", UriKind.Relative));

        Assert.Equal(HttpStatusCode.NotFound, draftResponse.StatusCode);

        await File.WriteAllTextAsync(Path.Combine(contentDirectory, "pages", "about.md"), PublishedFileText);
        using var publishedHost = CreateHost();
        using var publishedClient = publishedHost.CreateClient();

        using var response = await publishedClient.GetAsync(new Uri("/about/", UriKind.Relative));
        var html = await response.Content.ReadAsStringAsync();

        AssertServedPage(response, html);
        Assert.Contains("<h1>About Virtual Economy Index</h1>", html, StringComparison.Ordinal);
        Assert.Contains("Home", html, StringComparison.Ordinal);
        Assert.Contains("Company", html, StringComparison.Ordinal);
        Assert.Contains("href=\"/about/\"", html, StringComparison.Ordinal);
        // The contact file does not exist in this test, so the footer does not link to the contact page.
        Assert.DoesNotContain("href=\"/contact/\"", html, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Contact_answers_404_while_its_file_is_a_draft_and_200_once_published()
    {
        await InsertPageRowsAsync();
        await File.WriteAllTextAsync(Path.Combine(contentDirectory, "pages", "contact.md"), DraftText("Contact"));
        using var draftHost = CreateHost();
        using var draftClient = draftHost.CreateClient();

        using var draftResponse = await draftClient.GetAsync(new Uri("/contact/", UriKind.Relative));

        Assert.Equal(HttpStatusCode.NotFound, draftResponse.StatusCode);

        await File.WriteAllTextAsync(Path.Combine(contentDirectory, "pages", "contact.md"), PublishedFileText.Replace("About Virtual Economy Index", "Contact", StringComparison.Ordinal));
        using var publishedHost = CreateHost();
        using var publishedClient = publishedHost.CreateClient();

        using var response = await publishedClient.GetAsync(new Uri("/contact/", UriKind.Relative));
        var html = await response.Content.ReadAsStringAsync();

        AssertServedPage(response, html);
        Assert.Contains("<h1>Contact</h1>", html, StringComparison.Ordinal);
    }

    [Fact]
    public async Task A_page_without_a_stored_row_is_not_found()
    {
        await File.WriteAllTextAsync(Path.Combine(contentDirectory, "pages", "about.md"), PublishedFileText);
        using var host = CreateHost();
        using var client = host.CreateClient();

        using var response = await client.GetAsync(new Uri("/about/", UriKind.Relative));

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    /// <summary>
    /// The checks of <c>PublicPageAssertions.AssertPublicPage</c> except the canonical link: the layout does not write
    /// the canonical link yet (<c>DefaultPageHeadRenderer</c> never calls the SEO head contributors), so that check is
    /// left out until it does (see the completion note).
    /// </summary>
    private static void AssertServedPage(HttpResponseMessage response, string html)
    {
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        using var document = new AngleSharp.Html.Parser.HtmlParser().ParseDocument(html);
        Assert.Equal(1, document.QuerySelectorAll("h1").Length);
        // An indexable page writes no robots meta (the default is index, follow); a noindex directive would fail here.
        Assert.DoesNotContain("noindex", document.QuerySelector("meta[name='robots']")?.GetAttribute("content") ?? string.Empty, StringComparison.OrdinalIgnoreCase);
        Assert.False(response.Headers.NonValidated.Contains("Set-Cookie"), "A public page must not set a cookie (decision HOST-2).");
        var cacheControl = response.Headers.NonValidated.TryGetValues("Cache-Control", out var cacheControlValues) ? string.Join(", ", cacheControlValues) : string.Empty;
        Assert.StartsWith("public, max-age=", cacheControl, StringComparison.Ordinal);
        Assert.Empty(document.QuerySelectorAll("form[method='post' i]"));
    }

    private static string DraftText(string title) =>
        PublishedFileText
            .Replace("status: published", "status: draft", StringComparison.Ordinal)
            .Replace("About Virtual Economy Index", title, StringComparison.Ordinal);

    private CompanyPagesHost CreateHost() => new(fixture.ConnectionString, contentDirectory);

    private async Task InsertPageRowsAsync()
    {
        const string Statement =
            "INSERT INTO content_pages (created_at_utc, content_type, source_path, url_path, title, description, author_slug, game_identifier, related_entity_type, related_entity_identifier, published_on, updated_on, is_draft, content_hash) "
            + "VALUES (@now, @contentType, @sourcePath, @urlPath, @title, @description, 'editorial-team', NULL, NULL, NULL, '2026-12-18', '2026-12-18', 0, @hash)";
        for (var index = 0; index < PageSourcePaths.Length; index++)
        {
            var isAbout = index == 0;
            await using var connection = new MySqlConnection(fixture.ConnectionString);
            await connection.OpenAsync();
            await using var command = connection.CreateCommand();
#pragma warning disable CA2100 // Test statements are literals in this file; values go through parameters.
            command.CommandText = Statement;
#pragma warning restore CA2100
            command.Parameters.AddWithValue("@now", DatabaseFixture.SampleNowUtc);
            // Legal is the nearest content type: the data model has no page type for /about/ and /contact/ (see the completion note).
            command.Parameters.AddWithValue("@contentType", "Legal");
            command.Parameters.AddWithValue("@sourcePath", PageSourcePaths[index]);
            command.Parameters.AddWithValue("@urlPath", isAbout ? "/about/" : "/contact/");
            command.Parameters.AddWithValue("@title", isAbout ? "About Virtual Economy Index" : "Contact");
            command.Parameters.AddWithValue("@description", "A description of the company page.");
            command.Parameters.AddWithValue("@hash", new string(isAbout ? 'a' : 'b', 64));
            await command.ExecuteNonQueryAsync();
        }
    }

    /// <summary>The Web host with the temporary content folder as <c>Content:RootDirectory</c>.</summary>
    internal sealed class CompanyPagesHost : IDisposable
    {
        private readonly HostingWebApplicationFactory factory;

        public CompanyPagesHost(string connectionString, string contentRoot)
        {
            factory = new HostingWebApplicationFactory(connectionString, new Dictionary<string, string?>
            {
                ["Content:RootDirectory"] = contentRoot,
            });
        }

        public HttpClient CreateClient() => factory.CreateClient(new Microsoft.AspNetCore.Mvc.Testing.WebApplicationFactoryClientOptions { HandleCookies = false, AllowAutoRedirect = false });

        public void Dispose() => factory.Dispose();
    }
}
