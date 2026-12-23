using System.Net;
using AngleSharp.Html.Parser;
using VirtualEconomyIndex.Testing;
using VirtualEconomyIndex.Web.Tests.Hosting;
using VirtualEconomyIndex.Web.Tests.Pages.Support;

namespace VirtualEconomyIndex.Web.Tests.Pages.Marketplaces.List;

/// <summary>The page against the sample database (task WEB-035, convention W12 b).</summary>
[CollectionAttribute(DatabaseCollection.Name)]
[Trait("Category", "Integration")]
public sealed class MarketplaceListPageIntegrationTests(DatabaseFixture fixture) : IAsyncLifetime
{
    public async Task InitializeAsync() => await fixture.ResetAsync();

    public Task DisposeAsync() => Task.CompletedTask;

    [Fact]
    public async Task The_list_is_a_public_page_that_links_the_sample_data()
    {
        using var factory = new HostingWebApplicationFactory(fixture.ConnectionString);
        using var client = factory.CreateClient();

        using var response = await client.GetAsync(new Uri("/marketplaces/", UriKind.Relative));
        var html = await response.Content.ReadAsStringAsync();

        PublicPageAssertions.AssertPublicPage(response, html, "/marketplaces/", "index, follow, max-image-preview:large", "public");
        var document = new HtmlParser().ParseDocument(html);
        Assert.NotNull(document.QuerySelector("table.data-table tbody th a[href='/marketplaces/skinport/']"));
        Assert.NotNull(document.QuerySelector("a[href='/methodology/marketplace-fees/']"));

        // One seller fee is confirmed and no buyer fee, so only the first has a column.
        var headers = document.QuerySelectorAll("table.data-table thead th").Select(header => header.TextContent.Trim()).ToList();
        Assert.Contains(headers, header => header.StartsWith("Seller fee", StringComparison.Ordinal));
        Assert.DoesNotContain(headers, header => header.StartsWith("Buyer fee", StringComparison.Ordinal));
    }

    [Theory]
    [InlineData("/marketplaces/?sort=unknown")]
    public async Task An_unknown_game_page_or_order_is_a_404(string path)
    {
        using var factory = new HostingWebApplicationFactory(fixture.ConnectionString);
        using var client = factory.CreateClient();

        using var response = await client.GetAsync(new Uri(path, UriKind.Relative));

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }
}
