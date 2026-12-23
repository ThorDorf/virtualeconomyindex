using System.Net;
using AngleSharp.Html.Parser;
using MySqlConnector;
using VirtualEconomyIndex.Testing;
using VirtualEconomyIndex.Web.Tests.Hosting;
using VirtualEconomyIndex.Web.Tests.Pages.Support;

namespace VirtualEconomyIndex.Web.Tests.Pages.Containers.List;

/// <summary>The page against the sample database (task WEB-026, convention W12 b).</summary>
[CollectionAttribute(DatabaseCollection.Name)]
[Trait("Category", "Integration")]
public sealed class CaseListPageIntegrationTests(DatabaseFixture fixture) : IAsyncLifetime
{
    public async Task InitializeAsync() => await fixture.ResetAsync();

    // Other tests share the database, and its reset keeps the games.
    public async Task DisposeAsync() => await ExecuteAsync("DELETE FROM games WHERE slug = 'no-cases'");

    [Fact]
    public async Task The_list_is_a_public_page_that_links_the_sample_data()
    {
        using var factory = new HostingWebApplicationFactory(fixture.ConnectionString);
        using var client = factory.CreateClient();

        using var response = await client.GetAsync(new Uri("/cs2/cases/", UriKind.Relative));
        var html = await response.Content.ReadAsStringAsync();

        PublicPageAssertions.AssertPublicPage(response, html, "/cs2/cases/", "index, follow, max-image-preview:large", "public");
        var document = new HtmlParser().ParseDocument(html);
        Assert.Equal("Counter-Strike 2 case prices", document.QuerySelector("h1")!.TextContent.Trim());
        Assert.NotNull(document.QuerySelector("a.item-card__link[href='/cs2/cases/kilowatt-case/']"));
        Assert.NotNull(document.QuerySelector("[data-stage] .stage-graph"));
        Assert.NotNull(document.QuerySelector("a.item-stage__button[href='/indexes/cs2-case-index/']"));
        Assert.All(document.QuerySelectorAll("a[href*='sort=']"), link => Assert.Equal("nofollow", link.GetAttribute("rel")));
        Assert.Contains("\"ItemList\"", html, StringComparison.Ordinal);

        var sorted = await client.GetStringAsync(new Uri("/cs2/cases/?sort=price&direction=descending", UriKind.Relative));
        Assert.EndsWith("/cs2/cases/", new HtmlParser().ParseDocument(sorted).QuerySelector("link[rel='canonical']")!.GetAttribute("href"), StringComparison.Ordinal);
    }

    [Fact]
    public async Task The_table_view_keeps_every_figure()
    {
        using var factory = new HostingWebApplicationFactory(fixture.ConnectionString);
        using var client = factory.CreateClient();

        var document = new HtmlParser().ParseDocument(await client.GetStringAsync(new Uri("/cs2/cases/?columns=all", UriKind.Relative)));

        Assert.NotNull(document.QuerySelector("table.data-table tbody th a[href='/cs2/cases/kilowatt-case/']"));
        Assert.Equal(9, document.QuerySelectorAll("table.data-table thead th").Length);
    }

    [Theory]
    [InlineData("/nogame/cases/")]
    [InlineData("/cs2/cases/?page=2")]
    [InlineData("/cs2/cases/?sort=price&direction=ascending")]
    public async Task An_unknown_game_page_or_order_is_a_404(string path)
    {
        using var factory = new HostingWebApplicationFactory(fixture.ConnectionString);
        using var client = factory.CreateClient();

        using var response = await client.GetAsync(new Uri(path, UriKind.Relative));

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task A_released_game_without_cases_and_collections_has_neither_page_nor_sitemap_entry()
    {
        await ExecuteAsync("""
            INSERT INTO games (slug, name, short_name, economy_type, is_released, sort_order, created_at_utc)
            SELECT 'no-cases', 'No Cases', 'No Cases', economy_type, 1, 99, created_at_utc FROM games WHERE slug = 'cs2'
            """);

        using var factory = new HostingWebApplicationFactory(fixture.ConnectionString);
        using var client = factory.CreateClient();
        var sitemap = await client.GetStringAsync(new Uri("/sitemaps/pages-1.xml", UriKind.Relative));

        Assert.Contains("/no-cases/</loc>", sitemap, StringComparison.Ordinal);
        Assert.Contains("/cs2/cases/</loc>", sitemap, StringComparison.Ordinal);
        Assert.Contains("/cs2/collections/</loc>", sitemap, StringComparison.Ordinal);
        foreach (var path in new[] { "/no-cases/cases/", "/no-cases/collections/" })
        {
            using var response = await client.GetAsync(new Uri(path, UriKind.Relative));
            Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
            Assert.DoesNotContain(path, sitemap, StringComparison.Ordinal);
        }
    }

    private async Task ExecuteAsync(string statement)
    {
        await using var connection = new MySqlConnection(fixture.ConnectionString);
        await connection.OpenAsync();
        await using var command = connection.CreateCommand();
#pragma warning disable CA2100 // Test-only statements built from constants.
        command.CommandText = statement;
#pragma warning restore CA2100
        await command.ExecuteNonQueryAsync();
    }
}
