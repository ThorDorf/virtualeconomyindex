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
    public async Task The_item_page_has_the_chart_with_its_data_table_and_a_methodology_link_on_every_tile()
    {
        using var factory = new HostingWebApplicationFactory(fixture.ConnectionString);
        using var client = factory.CreateClient();

        using var response = await client.GetAsync(new Uri(RedlinePath, UriKind.Relative));
        var html = await response.Content.ReadAsStringAsync();

        PublicPageAssertions.AssertPublicPage(response, html, RedlinePath, "index, follow, max-image-preview:large", "public");
        var document = new HtmlParser().ParseDocument(html);
        var chart = document.QuerySelector("figure.price-chart#chart")!;
        Assert.Equal("Price history", chart.QuerySelector("h2")!.TextContent.Trim());
        Assert.NotEmpty(chart.QuerySelectorAll("details table tbody tr"));
        Assert.Equal(2, chart.QuerySelectorAll("a.range-buttons__locked[href='/pricing/']").Length);
        var tiles = document.QuerySelectorAll("dl.statistic-grid .statistic-tile");
        Assert.Equal(12, tiles.Length);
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
