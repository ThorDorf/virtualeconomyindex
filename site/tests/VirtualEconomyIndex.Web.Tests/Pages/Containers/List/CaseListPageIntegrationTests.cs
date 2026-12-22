using System.Net;
using AngleSharp.Html.Parser;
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

    public Task DisposeAsync() => Task.CompletedTask;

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
}
