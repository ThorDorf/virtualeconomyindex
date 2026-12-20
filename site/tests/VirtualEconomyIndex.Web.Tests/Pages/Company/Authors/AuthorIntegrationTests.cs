using System.Net;
using AngleSharp.Html.Parser;
using MySqlConnector;
using Testcontainers.MySql;
using VirtualEconomyIndex.Web.Tests.Features.Content.Documents;
using VirtualEconomyIndex.Web.Tests.Hosting;

namespace VirtualEconomyIndex.Web.Tests.Pages.Company.Authors;

/// <summary>
/// The author page in the one Web host against MySQL 8.4 in a container. The test writes the author's file into a temporary
/// content folder, and the stored rows of <c>content_pages</c> for the author, two articles and a file of another type.
/// </summary>
[Trait("Category", "Integration")]
public sealed class AuthorIntegrationTests : IAsyncLifetime, IDisposable
{
    private const string DatabaseName = "virtualeconomyindex";
    private const string RootPassword = "web-author-pages";
    private const string AuthorSlug = "editorial-team";
    private const string AuthorPath = "/authors/editorial-team/";
    private const string ArticleOfAuthorPath = "/learn/pricing-basics/";
    private const string ArticleOfOtherAuthorPath = "/learn/founder-note/";
    private const string EditorialTeamName = "Virtual Economy Index editorial team";
    private const string CacheControlPrefix = "public, max-age=";

    private const string AuthorFile = """
        ---
        title: "Virtual Economy Index editorial team"
        slug: "editorial-team"
        description: "The editorial team writes the site's texts. Drafts are made from the site's own data, and a named person reviews each one."
        type: author
        status: published
        game: all
        reviewer: "founder"
        reviewed: 2026-12-18
        published: 2026-12-18
        updated: 2026-12-18
        machine-assisted: false
        ---

        The editorial team writes the texts published under this name.
        """;

    private const string ArticleFile = """
        ---
        title: "Not an author"
        slug: "not-an-author"
        description: "A file of the article type stored under the author path, which must not be shown as an author."
        type: article
        status: published
        game: all
        reviewer: "founder"
        reviewed: 2026-12-18
        published: 2026-12-03
        updated: 2026-12-03
        machine-assisted: false
        ---

        Not an author.
        """;

    private readonly MySqlContainer container = new MySqlBuilder("mysql:8.4")
        .WithDatabase(DatabaseName)
        .WithUsername("root")
        .WithPassword(RootPassword)
        .WithCommand("--character-set-server=utf8mb4", "--collation-server=utf8mb4_0900_ai_ci")
        .Build();

    private readonly TemporaryContentRoot contentRoot = new();
    private HostingWebApplicationFactory? factory;

    public async Task InitializeAsync()
    {
        await container.StartAsync();
        var connectionString = $"Server={container.Hostname};Port={container.GetMappedPublicPort(MySqlBuilder.MySqlPort)};Database={DatabaseName};User ID=root;Password={RootPassword}";
        contentRoot.Write("authors/editorial-team.md", AuthorFile);
        factory = new HostingWebApplicationFactory(connectionString, new Dictionary<string, string?>
        {
            ["Database:MigrateAtStart"] = "true",
            ["Content:RootDirectory"] = contentRoot.ContentDirectory,
        });

        // The first client starts the host, which migrates the database before it answers.
        using var warmUp = factory.CreateClient();

        await InsertContentPageAsync("Author", "content/authors/editorial-team.md", AuthorPath, EditorialTeamName, AuthorSlug, null);
        await InsertContentPageAsync("Article", "content/articles/pricing-basics.md", ArticleOfAuthorPath, "Pricing basics", AuthorSlug, "2026-12-01");
        await InsertContentPageAsync("Article", "content/articles/founder-note.md", ArticleOfOtherAuthorPath, "A note from the founder", "founder", "2026-12-02");
        contentRoot.Write("articles/not-an-author.md", ArticleFile);
        await InsertContentPageAsync("Article", "content/articles/not-an-author.md", "/authors/not-an-author/", "Not an author", null, "2026-12-03");
    }

    public Task DisposeAsync() => container.DisposeAsync().AsTask();

    public void Dispose()
    {
        factory?.Dispose();
        contentRoot.Dispose();
    }

    [Fact]
    public async Task The_author_page_shows_the_name_the_body_and_the_article_list_with_the_public_page_headers()
    {
        using var client = factory!.CreateClient();

        using var response = await client.GetAsync(AuthorPath);
        var html = await response.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.False(response.Headers.NonValidated.Contains("Set-Cookie"), "A public page must not set a cookie (decision HOST-2).");
        var cacheControl = response.Headers.CacheControl?.ToString() ?? string.Empty;
        Assert.StartsWith(CacheControlPrefix, cacheControl, StringComparison.Ordinal);

        var document = new HtmlParser().ParseDocument(html);
        Assert.Equal(1, document.QuerySelectorAll("h1").Length);
        Assert.Equal(EditorialTeamName, document.QuerySelector("h1")?.TextContent.Trim());
        Assert.Equal(0, document.QuerySelectorAll("form[method='post' i]").Length);
        Assert.Contains("The editorial team writes the texts published under this name.", html, StringComparison.Ordinal);
        Assert.Equal("Articles by " + EditorialTeamName, document.QuerySelector("#author-articles-heading")?.TextContent.Trim());

        var articleLinks = document.QuerySelectorAll("#author-articles-heading ~ ul a")
            .Select(link => link.GetAttribute("href"))
            .ToList();
        Assert.Equal([ArticleOfAuthorPath], articleLinks);
    }

    [Fact]
    public async Task An_unknown_author_is_not_found()
    {
        using var client = factory!.CreateClient();

        using var response = await client.GetAsync("/authors/nobody-here/");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task A_file_of_another_type_under_the_author_path_is_not_found()
    {
        using var client = factory!.CreateClient();

        using var response = await client.GetAsync("/authors/not-an-author/");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    private async Task InsertContentPageAsync(
        string contentType,
        string sourcePath,
        string urlPath,
        string title,
        string? authorSlug,
        string? publishedOn)
    {
        await using var connection = new MySqlConnection(container.GetConnectionString());
        await connection.OpenAsync();
        await using var command = connection.CreateCommand();
        command.CommandText = """
            INSERT INTO content_pages
                (created_at_utc, content_type, source_path, url_path, title, description, author_slug, game_identifier,
                 related_entity_type, related_entity_identifier, published_on, updated_on, is_draft, content_hash)
            VALUES
                (UTC_TIMESTAMP(), @contentType, @sourcePath, @urlPath, @title, @description, @authorSlug, NULL,
                 NULL, NULL, @publishedOn, '2026-12-18', 0, @contentHash)
            """;
        command.Parameters.AddWithValue("@contentType", contentType);
        command.Parameters.AddWithValue("@sourcePath", sourcePath);
        command.Parameters.AddWithValue("@urlPath", urlPath);
        command.Parameters.AddWithValue("@title", title);
        command.Parameters.AddWithValue("@description", "A description of " + title + ".");
        command.Parameters.AddWithValue("@authorSlug", (object?)authorSlug ?? DBNull.Value);
        command.Parameters.AddWithValue("@publishedOn", (object?)publishedOn ?? DBNull.Value);
        command.Parameters.AddWithValue("@contentHash", new string('0', 64));
        await command.ExecuteNonQueryAsync();
    }
}
