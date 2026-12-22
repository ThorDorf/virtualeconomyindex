using System.Net;
using AngleSharp.Html.Parser;
using VirtualEconomyIndex.Testing;
using VirtualEconomyIndex.Web.Tests.Hosting;
using VirtualEconomyIndex.Web.Tests.Pages.Support;

namespace VirtualEconomyIndex.Web.Tests.Pages.Items.PriceHistory;

/// <summary>Sections 6 and 7 of the item page against the sample database (task WEB-021, convention W12 b).</summary>
[Collection(DatabaseCollection.Name)]
[Trait("Category", "Integration")]
public sealed class PriceHistoryIntegrationTests(DatabaseFixture fixture)
{
    private const string RedlinePath = "/cs2/items/ak-47-redline/";

    [Fact]
    public async Task The_item_page_stands_on_its_price_graph_and_has_the_data_table_and_a_methodology_link_on_every_number()
    {
        using var factory = new HostingWebApplicationFactory(fixture.ConnectionString);
        using var client = factory.CreateClient();

        using var response = await client.GetAsync(new Uri(RedlinePath, UriKind.Relative));
        var html = await response.Content.ReadAsStringAsync();

        PublicPageAssertions.AssertPublicPage(response, html, RedlinePath, "index, follow, max-image-preview:large", "public");
        var document = new HtmlParser().ParseDocument(html);
        var stage = document.QuerySelector(".item-stage#chart")!;
        var dataTableRows = document.QuerySelectorAll("[aria-label='Price history'] details table tbody tr");
        Assert.NotEmpty(dataTableRows);
        Assert.InRange(dataTableRows.Length, 2, stage.QuerySelector(".stage-graph")!.GetAttribute("data-values")!.Split(' ').Length);
        Assert.Equal(
            [RedlinePath + "?range=7-days", RedlinePath + "?range=30-days", RedlinePath],
            stage.QuerySelectorAll(".item-stage__actions .choice-control a").Select(link => link.GetAttribute("href")!));
        // The wear range is a fact of the catalogue, not a number that is calculated here.
        var tiles = document.QuerySelectorAll("section:not([aria-labelledby=wear-range-heading]) > dl.statistic-grid .statistic-tile");
        Assert.NotEmpty(tiles);
        Assert.All(tiles, tile => Assert.NotEmpty(tile.QuerySelector("dd")!.TextContent.Trim()));
        Assert.All(tiles, tile => Assert.StartsWith("/methodology/", tile.QuerySelector("dt a")!.GetAttribute("href"), StringComparison.Ordinal));
    }

    [Theory]
    [InlineData("?range=1-year")]
    [InlineData("?range=all")]
    public async Task A_locked_range_is_a_404(string query)
    {
        using var factory = new HostingWebApplicationFactory(fixture.ConnectionString);
        using var client = factory.CreateClient();

        using var response = await client.GetAsync(new Uri(RedlinePath + query, UriKind.Relative));

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }
}
