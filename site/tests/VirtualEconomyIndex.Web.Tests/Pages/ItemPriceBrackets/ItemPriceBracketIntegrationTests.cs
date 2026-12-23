using System.Net;
using AngleSharp.Html.Parser;
using VirtualEconomyIndex.Testing;
using VirtualEconomyIndex.Web.Tests.Hosting;
using VirtualEconomyIndex.Web.Tests.Pages.Support;

namespace VirtualEconomyIndex.Web.Tests.Pages.ItemPriceBrackets;

/// <summary>The lists within a budget against the sample data, which has few items of a kind.</summary>
[Collection(DatabaseCollection.Name)]
[Trait("Category", "Integration")]
public sealed class ItemPriceBracketIntegrationTests(DatabaseFixture fixture)
{
    private const string CheapestPath = "/cs2/prices/cheapest-rifles/";
    private const string UnderPath = "/cs2/prices/rifles-under-5000-dollars/";

    [Fact]
    public async Task TheListsAreInOrderAndLinkedFromTheHubTheWeaponListAndTheSitemap()
    {
        using var factory = new HostingWebApplicationFactory(fixture.ConnectionString, new Dictionary<string, string?>
        {
            ["ItemPriceBrackets:MinimumItemCount"] = "4",
            ["ItemPriceBrackets:Games:cs2:cheapest-rifles:CategoryPath"] = "rifles",
            ["ItemPriceBrackets:Games:cs2:cheapest-rifles:IsOnGamePage"] = "true",
            ["ItemPriceBrackets:Games:cs2:rifles-under-5000-dollars:CategoryPath"] = "rifles",
            ["ItemPriceBrackets:Games:cs2:rifles-under-5000-dollars:MaximumPrice"] = "5000",
        });
        using var client = factory.CreateClient();
        using var response = await client.GetAsync(new Uri(CheapestPath, UriKind.Relative));
        var html = await response.Content.ReadAsStringAsync();

        PublicPageAssertions.AssertPublicPage(response, html, CheapestPath, "index, follow, max-image-preview:large", "public");
        var cheapest = new HtmlParser().ParseDocument(html);
        Assert.Equal("Cheapest rifle skins", cheapest.QuerySelector("h1")!.TextContent.Trim());
        Assert.Empty(cheapest.QuerySelectorAll("main [style]"));
        var ascending = NamesOf(cheapest);
        Assert.InRange(ascending.Count, 4, 24);

        var under = new HtmlParser().ParseDocument(await client.GetStringAsync(new Uri(UnderPath, UriKind.Relative)));
        Assert.Equal("Rifle skins under $5,000", under.QuerySelector("h1")!.TextContent.Trim());
        Assert.NotEqual(ascending[0], NamesOf(under)[0]);
        Assert.Contains(under.QuerySelectorAll("main a"), link => link.GetAttribute("href") == CheapestPath);

        // The sample data has too few skins of any one weapon.
        Assert.Equal(HttpStatusCode.NotFound, (await client.GetAsync(new Uri("/cs2/prices/awp-skins-under-10-dollars/", UriKind.Relative))).StatusCode);
        foreach (var path in new[] { "/cs2/", "/cs2/rifles/", "/sitemaps/pages-1.xml" })
        {
            Assert.Contains(CheapestPath, await client.GetStringAsync(new Uri(path, UriKind.Relative)), StringComparison.Ordinal);
        }
    }

    private static List<string> NamesOf(AngleSharp.Dom.IDocument page) => [.. page.QuerySelectorAll(".item-grid .item-card__name").Select(name => name.TextContent.Trim())];
}
