using System.Net;
using System.Text.RegularExpressions;
using AngleSharp.Html.Parser;
using Microsoft.AspNetCore.Mvc.Testing;
using MySqlConnector;
using VirtualEconomyIndex.Testing;
using VirtualEconomyIndex.Web.Tests.Hosting;
using VirtualEconomyIndex.Web.Tests.Pages.Support;

namespace VirtualEconomyIndex.Web.Tests.Pages.Learn.Articles;

/// <summary>
/// <c>/learn/</c> and <c>/learn/{article}/</c> against the sample database (WEB-041 step 6). The article rows are copies of an
/// article row of the sample data. One test serves the repository's own content folder and requests every published article, so a
/// file the page cannot render fails the build instead of the live site.
/// </summary>
[Collection(DatabaseCollection.Name)]
[Trait("Category", "Integration")]
public sealed class LearnPagesIntegrationTests : IClassFixture<LearnPagesIntegrationTests.ResetAfterClass>, IAsyncLifetime, IDisposable
{
    private const string SampleArticlePath = "/learn/how-cs2-skin-prices-work/";

    private const string ArticlePath = "/learn/float-values/";

    private readonly DatabaseFixture fixture;
    private readonly string contentRoot = Path.Combine(Path.GetTempPath(), "learn-pages-" + Guid.NewGuid().ToString("N"));

    public LearnPagesIntegrationTests(DatabaseFixture fixture, ResetAfterClass resetAfterClass)
    {
        this.fixture = fixture;
        resetAfterClass.Fixture = fixture;
    }

    public async Task InitializeAsync()
    {
        await fixture.ResetAsync();
        Write("float-values.md", File("Float values", "float-values", "published", "The price is {{price:ak-47-redline}}. The unknown one is {{price:no-such-item}}.\n\n## First part\n\nText.\n\n## Second part\n\nText.\n"));
        Write("a-draft.md", File("A draft", "a-draft", "draft", "Text.\n"));
        Write("another.md", File("Another article", "another", "published", "Text.\n"));
        await InsertArticleRowAsync("float-values", "Float values");
        await InsertArticleRowAsync("a-draft", "A draft");
        await InsertArticleRowAsync("another", "Another article");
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
    public async Task The_article_is_a_public_page_with_byline_contents_and_live_prices()
    {
        using var host = CreateHost(contentRoot);
        using var client = host.Factory.CreateClient();

        using var response = await client.GetAsync(new Uri(ArticlePath, UriKind.Relative));
        var html = await response.Content.ReadAsStringAsync();

        PublicPageAssertions.AssertPublicPage(response, html, ArticlePath, "index, follow, max-image-preview:large", "public");
        var document = new HtmlParser().ParseDocument(html);
        Assert.Equal("Float values", Assert.Single(document.QuerySelectorAll("main h1")).TextContent.Trim());
        Assert.Contains("1 minute read", document.QuerySelector(".article-layout__byline")!.TextContent, StringComparison.Ordinal);
        Assert.Empty(document.QuerySelectorAll(".callout--takeaways"));
        Assert.Equal(
            document.QuerySelectorAll("article.prose h2").Select(heading => "#" + heading.Id),
            document.QuerySelectorAll(".article-layout > .article-contents a").Select(link => link.GetAttribute("href")));
        var opening = document.QuerySelector("article.prose p")!.TextContent;
        Assert.Matches(@"The price is \D*\d", opening);
        Assert.DoesNotContain("{{", opening, StringComparison.Ordinal);
        Assert.DoesNotContain("unknown", opening, StringComparison.Ordinal);

        var graph = document.QuerySelectorAll("script[type='application/ld+json']").Select(script => script.TextContent).ToList();
        Assert.Equal(1, graph.Sum(text => Regex.Count(text, "\"@type\":\\s*\"Article\"")));
        Assert.Contains(graph, text => text.Contains("\"datePublished\"", StringComparison.Ordinal) && text.Contains("\"dateModified\"", StringComparison.Ordinal));
    }

    [Fact]
    public async Task The_hub_is_a_public_page_that_links_to_the_articles()
    {
        using var host = CreateHost(contentRoot);
        using var client = host.Factory.CreateClient();

        using var response = await client.GetAsync(new Uri("/learn/", UriKind.Relative));
        var html = await response.Content.ReadAsStringAsync();

        PublicPageAssertions.AssertPublicPage(response, html, "/learn/", "index, follow, max-image-preview:large", "public");
        var document = new HtmlParser().ParseDocument(html);
        Assert.Equal("Learn", document.QuerySelector("main h1")!.TextContent.Trim());
        Assert.NotNull(document.QuerySelector($"main a[href='{ArticlePath}']"));
        Assert.Equal("Counter-Strike 2", document.QuerySelector("main h2#game-cs2")!.TextContent.Trim());
        Assert.NotNull(document.QuerySelector("main h2#game-cs2 ~ .editorial-tiles"));
    }

    [Theory]
    [InlineData("/learn/no-such-article/")]
    [InlineData("/learn/a-draft/")]
    public async Task An_unknown_article_and_a_draft_are_a_404(string path)
    {
        using var host = CreateHost(contentRoot);
        using var client = host.Factory.CreateClient();

        using var response = await client.GetAsync(new Uri(path, UriKind.Relative));

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task Every_published_article_of_the_repository_renders()
    {
        var repositoryContent = FindRepositoryContentFolder();
        var published = Directory.EnumerateFiles(Path.Combine(repositoryContent, "articles"), "*.md")
            .Where(path => System.IO.File.ReadLines(path).Any(line => line.StartsWith("status: published", StringComparison.Ordinal)))
            .Select(path => Path.GetFileNameWithoutExtension(path))
            .Order(StringComparer.Ordinal)
            .ToList();
        Assert.NotEmpty(published);
        foreach (var slug in published)
        {
            await InsertArticleRowAsync(slug, slug);
        }

        using var host = CreateHost(repositoryContent);
        using var client = host.Factory.CreateClient();

        var failures = new List<string>();
        foreach (var slug in published)
        {
            using var response = await client.GetAsync(new Uri("/learn/" + slug + "/", UriKind.Relative));
            if (response.StatusCode != HttpStatusCode.OK)
            {
                failures.Add(slug + ": " + (int)response.StatusCode);
                continue;
            }

            var document = new HtmlParser().ParseDocument(await response.Content.ReadAsStringAsync());
            if (document.QuerySelectorAll("main h2").Count(heading => heading.TextContent.Trim() == "Sources") != 1)
            {
                failures.Add(slug + ": not exactly one Sources section");
            }
        }

        Assert.Empty(failures);
    }

    private static string FindRepositoryContentFolder()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null)
        {
            var candidate = Path.Combine(directory.FullName, "content", "articles");
            if (Directory.Exists(candidate))
            {
                return Path.Combine(directory.FullName, "content");
            }

            directory = directory.Parent;
        }

        throw new InvalidOperationException("The repository's content folder was not found above the test output folder.");
    }

    private static string File(string title, string slug, string status, string body) =>
        "---\n"
        + $"title: \"{title}\"\n"
        + $"slug: {slug}\n"
        + "description: \"What the article explains about Counter-Strike 2 trading, in plain English, with live figures from the market and links to the sources.\"\n"
        + "type: article\n"
        + $"status: {status}\n"
        + "game: cs2\n"
        + "author: editorial-team\n"
        + "published: 2026-12-18\n"
        + "updated: 2026-12-19\n"
        + "takeaways:\n  - \"First.\"\n  - \"Second.\"\n  - \"Third.\"\n"
        + "---\n\n"
        + body;

    private void Write(string fileName, string text)
    {
        var directory = Path.Combine(contentRoot, "articles");
        Directory.CreateDirectory(directory);
        System.IO.File.WriteAllText(Path.Combine(directory, fileName), text);
    }

    private HostHolder CreateHost(string root) => new(new HostingWebApplicationFactory(
        fixture.ConnectionString,
        new Dictionary<string, string?> { ["Content:RootDirectory"] = root, ["Learn:ContentsMinimumWords"] = "0" }));

    private async Task InsertArticleRowAsync(string slug, string title)
    {
        await using var connection = new MySqlConnection(fixture.ConnectionString);
        await connection.OpenAsync();
        await using var command = connection.CreateCommand();
        command.CommandText =
            "INSERT INTO content_pages (created_at_utc, content_type, source_path, url_path, title, description, author_slug, game_identifier, "
            + "related_entity_type, related_entity_identifier, published_on, updated_on, is_draft, content_hash) "
            + "SELECT created_at_utc, content_type, @sourcePath, @urlPath, @title, description, author_slug, (SELECT identifier FROM games WHERE slug = 'cs2'), NULL, NULL, "
            + "published_on, updated_on, 0, SHA2(@sourcePath, 256) FROM content_pages WHERE url_path = '" + SampleArticlePath + "'";
        command.Parameters.AddWithValue("@sourcePath", "content/articles/" + slug + ".md");
        command.Parameters.AddWithValue("@urlPath", "/learn/" + slug + "/");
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
