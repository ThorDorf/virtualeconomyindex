using System.Net;
using AngleSharp.Html.Parser;
using MySqlConnector;
using VirtualEconomyIndex.Testing;
using VirtualEconomyIndex.Web.Tests.Hosting;
using VirtualEconomyIndex.Web.Tests.Pages.Support;

namespace VirtualEconomyIndex.Web.Tests.Pages.Updates;

/// <summary>
/// <c>/cs2/updates/</c> and <c>/cs2/updates/{slug}/</c> (tasks WEB-033 and WEB-034) against the sample database, whose one update is
/// the release of the Kilowatt Case. The texts are files of the test; one test renders every published update of the repository.
/// </summary>
[Collection(DatabaseCollection.Name)]
[Trait("Category", "Integration")]
public sealed class UpdatePagesIntegrationTests(DatabaseFixture fixture) : IAsyncLifetime, IDisposable
{
    private const string ListPath = "/cs2/updates/";
    private const string Robots = "index, follow, max-image-preview:large";

    private readonly string contentRoot = Path.Combine(Path.GetTempPath(), "update-pages-" + Guid.NewGuid().ToString("N"));
    private string releasePath = string.Empty;

    public async Task InitializeAsync()
    {
        await fixture.ResetAsync();
        releasePath = (await ReadAsync("SELECT url_path FROM content_pages WHERE content_type = 'Update'"))!;
        await ExecuteAsync("UPDATE content_pages SET source_path = 'content/updates/release.md' WHERE content_type = 'Update'");
        Write("release.md", File("Kilowatt Case", "published"));
    }

    public Task DisposeAsync() => fixture.ResetAsync();

    public void Dispose()
    {
        if (Directory.Exists(contentRoot))
        {
            Directory.Delete(contentRoot, recursive: true);
        }
    }

    [Fact]
    public async Task A_release_shows_its_items_the_market_since_and_the_text()
    {
        await AddUpdateAsync("older", "An older update");
        await ExecuteAsync("UPDATE reference_prices SET marketplace_count = 3");
        using var factory = CreateFactory(contentRoot);
        using var client = factory.CreateClient();

        using var response = await client.GetAsync(new Uri(releasePath, UriKind.Relative));
        var html = await response.Content.ReadAsStringAsync();

        PublicPageAssertions.AssertPublicPage(response, html, releasePath, Robots, "public");
        var document = new HtmlParser().ParseDocument(html);
        Assert.Equal("Kilowatt Case", document.QuerySelector("main h1")!.TextContent.Trim());
        Assert.StartsWith("Kilowatt Case: All Skins, Prices and Release Date", document.Title, StringComparison.Ordinal);
        Assert.Equal(3, document.QuerySelectorAll(".callout--takeaways li").Length);
        Assert.Equal(
            document.QuerySelectorAll("article.prose h2").Select(heading => "#" + heading.Id),
            document.QuerySelectorAll(".article-layout > .article-contents a").Select(link => link.GetAttribute("href")));
        var table = document.QuerySelector(".item-grid")!;
        Assert.NotNull(table.QuerySelector("a[href^='/cs2/items/']"));
        Assert.Contains("$", table.TextContent, StringComparison.Ordinal);
        Assert.NotNull(document.QuerySelector("article.prose a[href='/cs2/cases/kilowatt-case/']"));
        Assert.NotNull(document.QuerySelector("article.prose a[href^='/indexes/']"));
        Assert.NotNull(document.QuerySelector("main a[href='/cs2/updates/older/']"));
        Assert.NotNull(document.QuerySelector($"main a[href='{ListPath}']"));
        Assert.Contains("\"Article\"", document.QuerySelector("script[type='application/ld+json']")!.TextContent, StringComparison.Ordinal);
    }

    [Fact]
    public async Task An_item_without_a_price_says_that_its_price_is_pending()
    {
        await ExecuteAsync("UPDATE game_update_entities SET first_observed_price = NULL; DELETE FROM reference_prices");
        using var factory = CreateFactory(contentRoot);
        using var client = factory.CreateClient();

        var html = await client.GetStringAsync(new Uri(releasePath, UriKind.Relative));

        Assert.Contains("Price pending", new HtmlParser().ParseDocument(html).QuerySelector(".item-grid")!.TextContent, StringComparison.Ordinal);
    }

    [Fact]
    public async Task A_text_without_a_recorded_update_shows_without_market_figures()
    {
        await AddUpdateAsync("older", "An older update");
        using var factory = CreateFactory(contentRoot);
        using var client = factory.CreateClient();

        using var response = await client.GetAsync(new Uri("/cs2/updates/older/", UriKind.Relative));
        var html = await response.Content.ReadAsStringAsync();

        PublicPageAssertions.AssertPublicPage(response, html, "/cs2/updates/older/", Robots, "public");
        Assert.Null(new HtmlParser().ParseDocument(html).QuerySelector("article.prose .item-grid, #market-since"));
    }

    [Fact]
    public async Task A_draft_and_an_unknown_update_are_a_404_and_are_not_listed()
    {
        Write("release.md", File("Kilowatt Case", "draft"));
        await ExecuteAsync("UPDATE content_pages SET is_draft = 1 WHERE content_type = 'Update'");
        using var factory = CreateFactory(contentRoot);
        using var client = factory.CreateClient();

        foreach (var path in new[] { releasePath, "/cs2/updates/no-such-update/", "/no-such-game/updates/" })
        {
            using var response = await client.GetAsync(new Uri(path, UriKind.Relative));
            Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        }

        using var list = await client.GetAsync(new Uri(ListPath, UriKind.Relative));
        var html = await list.Content.ReadAsStringAsync();
        PublicPageAssertions.AssertPublicPage(list, html, ListPath, "noindex, follow", "public");
        Assert.Empty(new HtmlParser().ParseDocument(html).QuerySelectorAll("main a[href^='/cs2/updates/']"));
        Assert.DoesNotContain(ListPath, await client.GetStringAsync(new Uri("/sitemaps/pages-1.xml", UriKind.Relative)), StringComparison.Ordinal);
    }

    [Fact]
    public async Task The_list_the_game_page_and_the_sitemap_link_to_the_updates()
    {
        await ExecuteAsync("""
            INSERT INTO game_updates (created_at_utc, game_identifier, update_type, source_name, source_key, title, slug, published_at_utc, detected_at_utc, status)
                SELECT created_at_utc, game_identifier, 'Tournament', 'Manual', 'next-major', 'The next Major', 'next-major', '2099-01-01', detected_at_utc, 'Detected' FROM game_updates LIMIT 1
            """);
        using var factory = CreateFactory(contentRoot);
        using var client = factory.CreateClient();

        using var response = await client.GetAsync(new Uri(ListPath, UriKind.Relative));
        var html = await response.Content.ReadAsStringAsync();

        PublicPageAssertions.AssertPublicPage(response, html, ListPath, Robots, "public");
        var document = new HtmlParser().ParseDocument(html);
        Assert.Equal("Counter-Strike 2 updates", document.QuerySelector("main h1")!.TextContent.Trim());
        Assert.NotNull(document.QuerySelector($"main .editorial-tiles a[href='{releasePath}']"));
        var upcoming = Assert.Single(document.QuerySelectorAll("main li"), entry => entry.TextContent.Contains("The next Major", StringComparison.Ordinal));
        Assert.Null(upcoming.QuerySelector("a"));
        Assert.NotNull(upcoming.QuerySelector("time[datetime='2099-01-01']"));

        var hub = new HtmlParser().ParseDocument(await client.GetStringAsync(new Uri("/cs2/", UriKind.Relative)));
        Assert.NotNull(hub.QuerySelector($"main a[href='{releasePath}']"));
        Assert.NotNull(hub.QuerySelector($"main a[href='{ListPath}']"));
        Assert.Contains(ListPath, await client.GetStringAsync(new Uri("/sitemaps/pages-1.xml", UriKind.Relative)), StringComparison.Ordinal);
    }

    [Fact]
    public async Task Every_published_update_of_the_repository_renders()
    {
        var repositoryContent = FindRepositoryContentFolder();
        var published = Directory.EnumerateFiles(Path.Combine(repositoryContent, "updates"), "*.md")
            .Where(path => System.IO.File.ReadLines(path).Any(line => line.StartsWith("status: published", StringComparison.Ordinal)))
            .Select(path => Path.GetFileNameWithoutExtension(path))
            .Order(StringComparer.Ordinal)
            .ToList();
        Assert.NotEmpty(published);
        foreach (var slug in published)
        {
            await AddRowAsync(slug, slug);
        }

        using var factory = CreateFactory(repositoryContent);
        using var client = factory.CreateClient();
        foreach (var slug in published)
        {
            using var response = await client.GetAsync(new Uri(ListPath + slug + "/", UriKind.Relative));
            Assert.True(response.StatusCode == HttpStatusCode.OK, slug + ": " + (int)response.StatusCode);
            var document = new HtmlParser().ParseDocument(await response.Content.ReadAsStringAsync());
            Assert.Single(document.QuerySelectorAll("main h2"), heading => heading.TextContent.Trim() == "Sources");
            Assert.DoesNotContain("{{", document.QuerySelector("main")!.TextContent, StringComparison.Ordinal);
        }
    }

    private static string FindRepositoryContentFolder()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null && !Directory.Exists(Path.Combine(directory.FullName, "content", "updates")))
        {
            directory = directory.Parent;
        }

        return Path.Combine((directory ?? throw new InvalidOperationException("The repository's content folder was not found.")).FullName, "content");
    }

    private static string File(string title, string status) =>
        "---\n"
        + $"title: \"{title}\"\n"
        + "slug: release\n"
        + "description: \"What the update added to Counter-Strike 2, what it changed and how the prices moved afterwards, with live figures from the whole market.\"\n"
        + "type: update\n"
        + $"status: {status}\n"
        + "game: cs2\n"
        + "author: editorial-team\n"
        + "published: 2026-12-18\n"
        + "updated: 2026-12-19\n"
        + "takeaways:\n  - \"First.\"\n  - \"Second.\"\n  - \"Third.\"\n"
        + "---\n\n"
        + "The first paragraph.\n\n## What changed?\n\nText.\n";

    private void Write(string fileName, string text)
    {
        var directory = Path.Combine(contentRoot, "updates");
        Directory.CreateDirectory(directory);
        System.IO.File.WriteAllText(Path.Combine(directory, fileName), text);
    }

    private async Task AddUpdateAsync(string slug, string title)
    {
        Write(slug + ".md", File(title, "published"));
        await AddRowAsync(slug, title);
    }

    private HostingWebApplicationFactory CreateFactory(string root) => new(
        fixture.ConnectionString,
        new Dictionary<string, string?> { ["Content:RootDirectory"] = root });

    private Task AddRowAsync(string slug, string title) => ExecuteAsync(
        "INSERT INTO content_pages (created_at_utc, content_type, source_path, url_path, title, description, author_slug, game_identifier, published_on, updated_on, is_draft, content_hash) "
        + "SELECT created_at_utc, content_type, @sourcePath, @urlPath, @title, description, author_slug, game_identifier, published_on, updated_on, 0, SHA2(@sourcePath, 256) FROM content_pages WHERE content_type = 'Update' ORDER BY identifier LIMIT 1",
        ("@sourcePath", "content/updates/" + slug + ".md"),
        ("@urlPath", ListPath + slug + "/"),
        ("@title", title));

    private async Task<string?> ReadAsync(string statement)
    {
        await using var connection = new MySqlConnection(fixture.ConnectionString);
        await connection.OpenAsync();
        await using var command = connection.CreateCommand();
#pragma warning disable CA2100 // Test-only statements built from constants.
        command.CommandText = statement;
#pragma warning restore CA2100
        return (string?)await command.ExecuteScalarAsync();
    }

    private async Task ExecuteAsync(string statements, params (string Name, string Value)[] parameters)
    {
        await using var connection = new MySqlConnection(fixture.ConnectionString);
        await connection.OpenAsync();
        await using var command = connection.CreateCommand();
#pragma warning disable CA2100 // Test-only statements built from constants; values are parameters.
        command.CommandText = statements;
#pragma warning restore CA2100
        foreach (var (name, value) in parameters)
        {
            command.Parameters.AddWithValue(name, value);
        }

        await command.ExecuteNonQueryAsync();
    }
}
