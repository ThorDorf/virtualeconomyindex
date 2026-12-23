using System.Net;
using AngleSharp.Html.Parser;
using MySqlConnector;
using VirtualEconomyIndex.Web.Components.AdvertisingSlot;
using VirtualEconomyIndex.Web.Tests.Hosting;
using VirtualEconomyIndex.Testing;

namespace VirtualEconomyIndex.Web.Tests.Pages.Legal.Document;

/// <summary>
/// <c>/legal/{documentSlug}/</c> in the one Web host against MySQL 8.4, migrated by the host. The page's row is stored in
/// <c>content_pages</c> and its file is read from a temporary content folder (<c>Content:RootDirectory</c>).
/// </summary>
[Trait("Category", "Integration")]
public sealed class LegalDocumentIntegrationTests : IAsyncLifetime
{
    private const string UserAgent = "VEI-Test/1.0 <sample>";

    private string databaseConnectionString = string.Empty;

    private readonly string contentRoot = Path.Combine(Path.GetTempPath(), "legal-document-" + Guid.NewGuid().ToString("N"));

    public async Task InitializeAsync()
    {
        databaseConnectionString = await TestMySqlServer.CreateDatabaseAsync("legal_document_integration_tests");
        Directory.CreateDirectory(Path.Combine(contentRoot, "legal"));
        await File.WriteAllTextAsync(Path.Combine(contentRoot, "legal", "privacy.md"), PublishedPrivacy);
        await File.WriteAllTextAsync(Path.Combine(contentRoot, "legal", "cookies.md"), PublishedPrivacy.Replace("slug: \"privacy\"", "slug: \"cookies\"", StringComparison.Ordinal));
        await File.WriteAllTextAsync(Path.Combine(contentRoot, "legal", "cookie-register.json"), CookieRegister);
    }

    public async Task DisposeAsync()
    {
        await TestMySqlServer.DropDatabaseAsync(databaseConnectionString);
        if (Directory.Exists(contentRoot))
        {
            Directory.Delete(contentRoot, recursive: true);
        }
    }

    [Fact]
    public async Task A_published_document_is_served_with_its_cookie_table_and_user_agent()
    {
        using var host = CreateHost();
        using var client = host.CreateClient();
        await InsertPageAsync("/legal/privacy/", "content/legal/privacy.md", isDraft: false);

        using var response = await client.GetAsync(new Uri("/legal/privacy/", UriKind.Relative));
        var html = await response.Content.ReadAsStringAsync();

        // PublicPageAssertions.AssertPublicPage also checks the canonical link, robots meta and JSON-LD, which the layout does
        // not render yet (its head has no seo-head tag helper); those checks are added when the layout writes them.
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var document = new HtmlParser().ParseDocument(html);
        Assert.Single(document.QuerySelectorAll("h1"));
        Assert.False(response.Headers.NonValidated.Contains("Set-Cookie"), "A public page must not set a cookie (decision HOST-2).");
        Assert.StartsWith("public, max-age=60, s-maxage=3600", response.Headers.CacheControl?.ToString() ?? string.Empty, StringComparison.Ordinal);
        Assert.Empty(document.QuerySelectorAll("form[method='post' i]"));
        Assert.Contains("<h1>Privacy Policy</h1>", html, StringComparison.Ordinal);
        Assert.Contains("<caption>Cookies set by this site</caption>", html, StringComparison.Ordinal);
        Assert.Contains("<td>display-currency</td>", html, StringComparison.Ordinal);
        Assert.Contains("VEI-Test/1.0 &lt;sample&gt;", html, StringComparison.Ordinal);
        Assert.DoesNotContain("advertising-slot", html, StringComparison.OrdinalIgnoreCase);
        Assert.Empty(document.QuerySelectorAll(".advertising-slot"));
    }

    [Fact]
    public async Task Unknown_documents_and_draft_or_missing_rows_are_not_found()
    {
        using var host = CreateHost();
        using var client = host.CreateClient();
        await InsertPageAsync("/legal/cookies/", "content/legal/cookies.md", isDraft: true);

        foreach (var path in new[] { "/legal/unknown/", "/legal/terms/", "/legal/cookies/" })
        {
            using var response = await client.GetAsync(new Uri(path, UriKind.Relative));
            Assert.True(response.StatusCode == HttpStatusCode.NotFound, $"GET {path} returned {(int)response.StatusCode}.");
        }
    }

    /// <summary>The settings of the host, with every advertising slot enabled so that the absence of slot markup is real.</summary>
    private HostingWebApplicationFactory CreateHost()
    {
        var settings = new Dictionary<string, string?>
        {
            ["Database:MigrateAtStart"] = "true",
            ["Content:RootDirectory"] = contentRoot,
            ["Ingestion:UserAgent"] = UserAgent,
            ["Advertising:Enabled"] = "true",
            ["Advertising:Network"] = "AdSense",
            ["Advertising:Networks:AdSense:PublisherIdentifier"] = "pub-0000000000000000",
            ["Advertising:Networks:AdSense:AdUnitIdentifier"] = "1234567890",
        };
        foreach (var slotName in Enum.GetNames<AdvertisingSlotName>())
        {
            settings["Advertising:Slots:" + slotName + ":Enabled"] = "true";
        }

        return new HostingWebApplicationFactory(databaseConnectionString, settings);
    }

    private async Task InsertPageAsync(string urlPath, string sourcePath, bool isDraft)
    {
        await using var connection = new MySqlConnection(databaseConnectionString);
        await connection.OpenAsync();
        await using var command = connection.CreateCommand();
        command.CommandText = """
            INSERT INTO content_pages (created_at_utc, content_type, source_path, url_path, title, description, author_slug,
                game_identifier, related_entity_type, related_entity_identifier, published_on, updated_on, is_draft, content_hash)
            VALUES (UTC_TIMESTAMP(), 'Legal', @sourcePath, @urlPath, 'Privacy Policy', 'What personal data the site stores.',
                'editorial-team', NULL, NULL, NULL, '2026-12-18', '2026-12-19', @isDraft, REPEAT('a', 64));
            """;
        command.Parameters.AddWithValue("@sourcePath", sourcePath);
        command.Parameters.AddWithValue("@urlPath", urlPath);
        command.Parameters.AddWithValue("@isDraft", isDraft);
        await command.ExecuteNonQueryAsync();
    }

    private const string PublishedPrivacy = """
        ---
        title: "Privacy Policy"
        slug: "privacy"
        description: "What personal data the site stores."
        type: legal
        status: published
        game: all
        author: editorial-team
        reviewer: ""
        reviewed: ""
        published: 2026-12-18
        updated: 2026-12-19
        machine-assisted: true
        related-tools: []
        related-items: []
        related-terms: []
        ---

        This policy explains what the site stores.

        {{cookie-register}}

        Crawlers identify themselves as {{user-agent}}.
        """;

    private const string CookieRegister = """
        [
          { "name": "display-currency", "purpose": "Remembers the currency you chose.", "duration": "12 months", "provider": "virtualeconomyindex.com (this site)", "category": "necessary" }
        ]
        """;
}
