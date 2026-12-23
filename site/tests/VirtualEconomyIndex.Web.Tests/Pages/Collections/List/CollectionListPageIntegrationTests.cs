using System.Net;
using AngleSharp.Html.Parser;
using VirtualEconomyIndex.Testing;
using VirtualEconomyIndex.Web.Tests.Hosting;
using VirtualEconomyIndex.Web.Tests.Pages.Support;

namespace VirtualEconomyIndex.Web.Tests.Pages.Collections.List;

/// <summary>The page against the sample database (task WEB-030, convention W12 b).</summary>
[CollectionAttribute(DatabaseCollection.Name)]
[Trait("Category", "Integration")]
public sealed class CollectionListPageIntegrationTests(DatabaseFixture fixture) : IAsyncLifetime
{
    public async Task InitializeAsync() => await fixture.ResetAsync();

    public Task DisposeAsync() => Task.CompletedTask;

    [Fact]
    public async Task The_list_is_a_public_page_that_links_the_sample_data()
    {
        using var factory = new HostingWebApplicationFactory(fixture.ConnectionString);
        using var client = factory.CreateClient();

        using var response = await client.GetAsync(new Uri("/cs2/collections/", UriKind.Relative));
        var html = await response.Content.ReadAsStringAsync();

        PublicPageAssertions.AssertPublicPage(response, html, "/cs2/collections/", "index, follow, max-image-preview:large", "public");
        var document = new HtmlParser().ParseDocument(html);
        Assert.NotNull(document.QuerySelector("a.item-card__link[href='/cs2/collections/the-kilowatt-collection/']"));
        Assert.NotNull(document.QuerySelector("main time[datetime]"));
        Assert.Contains("\"ItemList\"", html, StringComparison.Ordinal);
    }

    [Fact]
    public async Task The_table_view_lists_the_same_collections()
    {
        using var factory = new HostingWebApplicationFactory(fixture.ConnectionString);
        using var client = factory.CreateClient();

        var document = new HtmlParser().ParseDocument(await client.GetStringAsync(new Uri("/cs2/collections/?columns=all", UriKind.Relative)));

        Assert.NotNull(document.QuerySelector("table.data-table tbody th a[href='/cs2/collections/the-kilowatt-collection/']"));
    }

    [Theory]
    [InlineData("/nogame/collections/")]
    [InlineData("/cs2/collections/?sort=unknown")]
    public async Task An_unknown_game_page_or_order_is_a_404(string path)
    {
        using var factory = new HostingWebApplicationFactory(fixture.ConnectionString);
        using var client = factory.CreateClient();

        using var response = await client.GetAsync(new Uri(path, UriKind.Relative));

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }
}
