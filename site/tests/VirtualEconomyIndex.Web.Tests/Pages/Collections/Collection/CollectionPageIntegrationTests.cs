using System.Net;
using AngleSharp.Html.Parser;
using VirtualEconomyIndex.Testing;
using VirtualEconomyIndex.Web.Tests.Hosting;
using VirtualEconomyIndex.Web.Tests.Pages.Support;
using static VirtualEconomyIndex.Web.Tests.Pages.Collections.Collection.CollectionTestSupport;

namespace VirtualEconomyIndex.Web.Tests.Pages.Collections.Collection;

/// <summary>The collection page against the sample database (task WEB-031 step 5, convention W12 b).</summary>
[CollectionAttribute(DatabaseCollection.Name)]
[Trait("Category", "Integration")]
public sealed class CollectionPageIntegrationTests(DatabaseFixture fixture) : IAsyncLifetime
{
    public async Task InitializeAsync() => await fixture.ResetAsync();

    public Task DisposeAsync() => Task.CompletedTask;

    [Fact]
    public async Task The_collection_page_is_a_public_page_with_tiles_and_tables_of_item_links()
    {
        using var factory = new HostingWebApplicationFactory(fixture.ConnectionString);
        using var client = factory.CreateClient();

        using var response = await client.GetAsync(new Uri(CollectionPagePath, UriKind.Relative));
        var html = await response.Content.ReadAsStringAsync();

        PublicPageAssertions.AssertPublicPage(response, html, CollectionPagePath, "index, follow, max-image-preview:large", "public");
        var document = new HtmlParser().ParseDocument(html);
        Assert.Equal("The Kilowatt Collection", document.QuerySelector("h1")!.TextContent.Trim());
        Assert.Equal(5, document.QuerySelectorAll("dl.statistic-grid .statistic-tile").Length);
        Assert.NotEmpty(document.QuerySelectorAll("table.data-table tbody th a[href^='/cs2/items/']"));
        Assert.Contains("\"ItemList\"", html, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("/cs2/collections/no-such-collection/")]
    [InlineData("/nogame/collections/the-kilowatt-collection/")]
    public async Task An_unknown_collection_or_game_is_a_404(string path)
    {
        using var factory = new HostingWebApplicationFactory(fixture.ConnectionString);
        using var client = factory.CreateClient();

        using var response = await client.GetAsync(new Uri(path, UriKind.Relative));

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }
}
