using System.Net;
using AngleSharp.Html.Parser;
using VirtualEconomyIndex.Testing;
using VirtualEconomyIndex.Web.Tests.Hosting;
using VirtualEconomyIndex.Web.Tests.Pages.Support;

namespace VirtualEconomyIndex.Web.Tests.Pages.Games.Hub;

/// <summary>The game hub against the sample database (task WEB-017 step 5, convention W12 b).</summary>
[Collection(DatabaseCollection.Name)]
[Trait("Category", "Integration")]
public sealed class GameHubIntegrationTests(DatabaseFixture fixture)
{
    private const string HubPath = "/cs2/";

    [Fact]
    public async Task The_hub_is_a_public_page_with_categories_a_chart_and_items_as_current()
    {
        using var factory = new HostingWebApplicationFactory(fixture.ConnectionString);
        using var client = factory.CreateClient();

        using var response = await client.GetAsync(new Uri(HubPath, UriKind.Relative));
        var html = await response.Content.ReadAsStringAsync();

        PublicPageAssertions.AssertPublicPage(response, html, HubPath, "index, follow, max-image-preview:large", "public");
        var document = new HtmlParser().ParseDocument(html);
        Assert.Equal("Counter-Strike 2 skin prices", document.QuerySelector("h1")!.TextContent.Trim());
        Assert.NotNull(document.QuerySelector("main a[href='/cs2/rifles/']"));
        Assert.NotNull(document.QuerySelector("main .stage-graph"));
        Assert.NotEmpty(document.QuerySelectorAll(".market-map__tile"));
        Assert.Contains(document.QuerySelectorAll("header a[aria-current]"), link => link.TextContent.Trim() == "Items" && link.GetAttribute("href") == HubPath);
    }

    [Fact]
    public async Task An_unknown_game_is_a_404()
    {
        using var factory = new HostingWebApplicationFactory(fixture.ConnectionString);
        using var client = factory.CreateClient();

        using var response = await client.GetAsync(new Uri("/unknown-game/", UriKind.Relative));

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }
}
