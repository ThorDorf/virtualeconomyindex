using System.Net;
using AngleSharp.Html.Parser;
using Microsoft.AspNetCore.Mvc.Testing;
using MySqlConnector;
using VirtualEconomyIndex.Testing;
using VirtualEconomyIndex.Web.Tests.Hosting;
using VirtualEconomyIndex.Web.Tests.Pages.Support;

namespace VirtualEconomyIndex.Web.Tests.Pages.Glossary.Terms;

/// <summary>
/// <c>/glossary/</c> and <c>/glossary/{term}/</c> against the sample database (WEB-042 step 6). The sample data stores the row
/// of <c>/glossary/float-value/</c>; the other rows are copies of it. One test serves the repository's own content folder and
/// requests every published glossary file, so a file the page cannot render fails the build instead of the live site.
/// </summary>
[Collection(DatabaseCollection.Name)]
[Trait("Category", "Integration")]
public sealed class GlossaryPagesIntegrationTests : IClassFixture<GlossaryPagesIntegrationTests.ResetAfterClass>, IAsyncLifetime, IDisposable
{
    private const string FloatValuePath = "/glossary/float-value/";

    private readonly DatabaseFixture fixture;
    private readonly string contentRoot = Path.Combine(Path.GetTempPath(), "glossary-pages-" + Guid.NewGuid().ToString("N"));

    public GlossaryPagesIntegrationTests(DatabaseFixture fixture, ResetAfterClass resetAfterClass)
    {
        this.fixture = fixture;
        resetAfterClass.Fixture = fixture;
    }

    public async Task InitializeAsync()
    {
        await fixture.ResetAsync();
        Write("float-value.md", File(
            "Float value",
            "float-value",
            "A float value is a number between 0.00 and 1.00 that shows how worn a skin is.",
            "related-terms:\n  - wear\n  - factory-new\n  - not-published\n",
            "A float value is a number between 0.00 and 1.00 that shows how worn a skin is.\n\n## Explanation\n\nThe game sets it once.\n\n## Example\n\nA float value of 0.0699 is Factory New.\n\n## Related terms\n\n- [Wear](/glossary/wear/)\n"));
        Write("wear.md", File("Wear (exterior)", "wear", "Wear is the exterior of a skin.", string.Empty, "Wear is the exterior of a skin.\n\n## Example\n\nFactory New.\n"));
        Write("factory-new.md", File("Factory New", "factory-new", "Factory New is the best exterior.", string.Empty, "Factory New is the best exterior.\n\n## Example\n\nA float value below 0.07.\n"));
        await InsertCopyOfFloatValueRowAsync("/glossary/wear/", "content/glossary/wear.md", "Wear (exterior)");
        await InsertCopyOfFloatValueRowAsync("/glossary/factory-new/", "content/glossary/factory-new.md", "Factory New");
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
    public async Task The_term_page_is_a_public_page_with_the_definition_first_and_the_related_terms()
    {
        using var host = CreateHost(contentRoot);
        using var client = host.Factory.CreateClient();

        using var response = await client.GetAsync(new Uri(FloatValuePath, UriKind.Relative));
        var html = await response.Content.ReadAsStringAsync();

        PublicPageAssertions.AssertPublicPage(response, html, FloatValuePath, "index, follow, max-image-preview:large", "public");
        var document = new HtmlParser().ParseDocument(html);
        Assert.Equal("Float value", document.QuerySelector("main h1")!.TextContent.Trim());
        var definition = document.QuerySelector("main .item-stage__lead")!.TextContent.Trim();
        Assert.Equal("A float value is a number between 0.00 and 1.00 that shows how worn a skin is.", definition);
        Assert.Equal(1, CountOccurrences(document.QuerySelector("main")!.TextContent, definition));
        Assert.Contains(document.QuerySelectorAll("main h2"), heading => heading.TextContent.Trim() == "Explanation");
        Assert.Contains("0.0699", document.QuerySelector("main")!.TextContent, StringComparison.Ordinal);
        var related = document.QuerySelectorAll("main .glossary-term .term-list a").Select(link => link.GetAttribute("href")).ToList();
        Assert.Equal(["/glossary/wear/", "/glossary/factory-new/"], related);
        Assert.Contains("\"DefinedTerm\"", html, StringComparison.Ordinal);
        Assert.Contains("\"inDefinedTermSet\":\"https://", html, StringComparison.Ordinal);
    }

    [Fact]
    public async Task The_hub_is_a_public_page_that_links_to_every_term()
    {
        using var host = CreateHost(contentRoot);
        using var client = host.Factory.CreateClient();

        using var response = await client.GetAsync(new Uri("/glossary/", UriKind.Relative));
        var html = await response.Content.ReadAsStringAsync();

        PublicPageAssertions.AssertPublicPage(response, html, "/glossary/", "index, follow, max-image-preview:large", "public");
        var document = new HtmlParser().ParseDocument(html);
        Assert.Equal("Glossary", document.QuerySelector("main h1")!.TextContent.Trim());
        var links = document.QuerySelectorAll("main .term-list a").Select(link => link.GetAttribute("href")).ToList();
        Assert.Equal(["/glossary/factory-new/", FloatValuePath, "/glossary/wear/"], links);
    }

    [Theory]
    [InlineData("/glossary/no-such-term/")]
    [InlineData("/glossary/not-published/")]
    public async Task An_unknown_term_is_a_404(string path)
    {
        using var host = CreateHost(contentRoot);
        using var client = host.Factory.CreateClient();

        using var response = await client.GetAsync(new Uri(path, UriKind.Relative));

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task Every_published_glossary_file_of_the_repository_renders()
    {
        var repositoryContent = FindRepositoryContentFolder();
        var published = Directory.EnumerateFiles(Path.Combine(repositoryContent, "glossary"), "*.md")
            .Where(path => System.IO.File.ReadLines(path).Any(line => line.StartsWith("status: published", StringComparison.Ordinal)))
            .Select(Path.GetFileNameWithoutExtension)
            .Order(StringComparer.Ordinal)
            .ToList();
        Assert.NotEmpty(published);
        foreach (var slug in published.Where(slug => slug is not ("float-value" or "wear" or "factory-new")))
        {
            await InsertCopyOfFloatValueRowAsync("/glossary/" + slug + "/", "content/glossary/" + slug + ".md", slug!);
        }

        using var host = CreateHost(repositoryContent);
        using var client = host.Factory.CreateClient();

        var failures = new List<string>();
        foreach (var slug in published)
        {
            using var response = await client.GetAsync(new Uri("/glossary/" + slug + "/", UriKind.Relative));
            if (response.StatusCode != HttpStatusCode.OK)
            {
                failures.Add(slug + ": " + (int)response.StatusCode);
            }
        }

        Assert.Empty(failures);
    }

    private static int CountOccurrences(string text, string value)
    {
        var count = 0;
        for (var index = text.IndexOf(value, StringComparison.Ordinal); index >= 0; index = text.IndexOf(value, index + value.Length, StringComparison.Ordinal))
        {
            count++;
        }

        return count;
    }

    private static string FindRepositoryContentFolder()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null)
        {
            var candidate = Path.Combine(directory.FullName, "content", "glossary");
            if (Directory.Exists(candidate))
            {
                return Path.Combine(directory.FullName, "content");
            }

            directory = directory.Parent;
        }

        throw new InvalidOperationException("The repository's content folder was not found above the test output folder.");
    }

    private static string File(string term, string slug, string shortDefinition, string extraFrontMatter, string body) =>
        "---\n"
        + $"title: \"{term}\"\n"
        + $"slug: {slug}\n"
        + "description: \"The meaning of a Counter-Strike 2 trading term in plain English, with an example from the market and links to the related terms.\"\n"
        + "type: glossary\n"
        + "status: published\n"
        + "game: cs2\n"
        + "published: 2026-12-18\n"
        + "updated: 2026-12-19\n"
        + $"term: \"{term}\"\n"
        + $"short-definition: \"{shortDefinition}\"\n"
        + extraFrontMatter
        + "---\n\n"
        + body;

    private void Write(string fileName, string text)
    {
        var directory = Path.Combine(contentRoot, "glossary");
        Directory.CreateDirectory(directory);
        System.IO.File.WriteAllText(Path.Combine(directory, fileName), text);
    }

    private HostHolder CreateHost(string root) => new(new HostingWebApplicationFactory(
        fixture.ConnectionString,
        new Dictionary<string, string?> { ["Content:RootDirectory"] = root, ["RateLimiting:Pages:PermitLimit"] = "100000" }));

    private async Task InsertCopyOfFloatValueRowAsync(string urlPath, string sourcePath, string title)
    {
        await using var connection = new MySqlConnection(fixture.ConnectionString);
        await connection.OpenAsync();
        await using var command = connection.CreateCommand();
        command.CommandText =
            "INSERT INTO content_pages (created_at_utc, content_type, source_path, url_path, title, description, author_slug, game_identifier, "
            + "related_entity_type, related_entity_identifier, published_on, updated_on, is_draft, content_hash) "
            + "SELECT created_at_utc, content_type, @sourcePath, @urlPath, @title, description, author_slug, game_identifier, NULL, NULL, "
            + "published_on, updated_on, 0, SHA2(@sourcePath, 256) FROM content_pages WHERE url_path = '" + FloatValuePath + "'";
        command.Parameters.AddWithValue("@sourcePath", sourcePath);
        command.Parameters.AddWithValue("@urlPath", urlPath);
        command.Parameters.AddWithValue("@title", title);
        await command.ExecuteNonQueryAsync();
    }

    /// <summary>Disposes the factory with the client of a test.</summary>
    private sealed class HostHolder(HostingWebApplicationFactory baseFactory) : IDisposable
    {
        public WebApplicationFactory<Program> Factory => baseFactory;

        public void Dispose() => baseFactory.Dispose();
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
