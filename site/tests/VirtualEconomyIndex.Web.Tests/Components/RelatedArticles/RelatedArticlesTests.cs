using System.Net;
using AngleSharp.Html.Parser;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using MySqlConnector;
using VirtualEconomyIndex.Testing;
using VirtualEconomyIndex.Web.Components.RelatedArticles;
using VirtualEconomyIndex.Web.Tests.Hosting;

namespace VirtualEconomyIndex.Web.Tests.Components.RelatedArticles;

/// <summary>The shipped row of articles against the articles of the repository.</summary>
[Collection(DatabaseCollection.Name)]
[Trait("Category", "Integration")]
public sealed class RelatedArticlesTests(DatabaseFixture fixture) : IAsyncLifetime
{
    private const string ToolPath = "/cs2/tools/float-ranges/";
    private static readonly string ContentFolder = FindContentFolder();

    public Task InitializeAsync() => fixture.ResetAsync();

    public Task DisposeAsync() => fixture.ResetAsync();

    [Fact]
    public void Every_configured_article_is_a_published_file_and_no_page_names_one_twice()
    {
        using var factory = CreateFactory();
        var pages = factory.Services.GetRequiredService<IOptions<RelatedArticlesOptions>>().Value.Pages;

        Assert.NotEmpty(pages);
        Assert.All(pages, page =>
        {
            Assert.StartsWith("/", page.Key, StringComparison.Ordinal);
            Assert.EndsWith("/", page.Key, StringComparison.Ordinal);
            Assert.Equal(page.Value.Distinct(), page.Value);
        });
        Assert.All(pages.Values.SelectMany(slugs => slugs).Distinct(), slug =>
            Assert.Contains("status: published", File.ReadAllText(Path.Combine(ContentFolder, "articles", slug + ".md")), StringComparison.Ordinal));
    }

    [Fact]
    public async Task A_page_shows_its_published_articles_as_links()
    {
        using var factory = CreateFactory();
        using var client = factory.CreateClient();
        var slug = factory.Services.GetRequiredService<IOptions<RelatedArticlesOptions>>().Value.Pages[ToolPath][0];
        await InsertArticleAsync(slug);

        using var response = await client.GetAsync(new Uri(ToolPath, UriKind.Relative));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var section = new HtmlParser().ParseDocument(await response.Content.ReadAsStringAsync()).QuerySelector("[aria-labelledby=related-articles-heading]")!;
        Assert.Equal("/learn/" + slug + "/", Assert.Single(section.QuerySelectorAll("a")).GetAttribute("href"));
        Assert.Empty(section.QuerySelectorAll("partial"));
    }

    [Fact]
    public async Task A_page_whose_articles_are_not_published_yet_has_no_empty_row()
    {
        using var factory = CreateFactory();
        using var client = factory.CreateClient();

        Assert.DoesNotContain("related-articles-heading", await client.GetStringAsync(new Uri(ToolPath, UriKind.Relative)), StringComparison.Ordinal);
    }

    private HostingWebApplicationFactory CreateFactory() =>
        new(fixture.ConnectionString, new Dictionary<string, string?> { ["Content:RootDirectory"] = ContentFolder });

    private static string FindContentFolder()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null && !Directory.Exists(Path.Combine(directory.FullName, "content", "articles")))
        {
            directory = directory.Parent;
        }

        return Path.Combine(directory!.FullName, "content");
    }

    private async Task InsertArticleAsync(string slug)
    {
        await using var connection = new MySqlConnection(fixture.ConnectionString);
        await connection.OpenAsync();
        await using var command = connection.CreateCommand();
        command.CommandText = """
            DELETE FROM content_pages WHERE url_path LIKE '/learn/%';
            INSERT INTO content_pages (created_at_utc, content_type, source_path, url_path, title, description, author_slug, published_on, updated_on, is_draft, content_hash)
                VALUES (UTC_TIMESTAMP(), 'Article', CONCAT('content/articles/', @slug, '.md'), CONCAT('/learn/', @slug, '/'), @slug, @slug, 'editorial-team', UTC_DATE(), UTC_DATE(), 0, SHA2(@slug, 256));
            """;
        command.Parameters.AddWithValue("@slug", slug);
        await command.ExecuteNonQueryAsync();
    }
}
