using System.Net;
using AngleSharp.Html.Parser;
using VirtualEconomyIndex.Testing;
using VirtualEconomyIndex.Web.Tests.Hosting;
using VirtualEconomyIndex.Web.Tests.Pages.Support;

namespace VirtualEconomyIndex.Web.Tests.Pages.Company.Pricing;

/// <summary>The pricing page (task WEB-053, convention W12 b).</summary>
[Collection(DatabaseCollection.Name)]
[Trait("Category", "Integration")]
public sealed class PricingIntegrationTests(DatabaseFixture fixture)
{
    [Fact]
    public async Task Before_billing_the_page_offers_nothing_for_sale_and_is_not_indexed()
    {
        using var factory = new HostingWebApplicationFactory(fixture.ConnectionString);
        using var client = factory.CreateClient();

        using var response = await client.GetAsync(new Uri("/pricing/?billing=annual&currency=eur", UriKind.Relative));
        var html = await response.Content.ReadAsStringAsync();

        PublicPageAssertions.AssertPublicPage(response, html, "/pricing/", "noindex, follow", "public");
        var main = new HtmlParser().ParseDocument(html).QuerySelector("main")!;
        Assert.Equal("Pricing", main.QuerySelector("h1")!.TextContent.Trim());
        Assert.DoesNotContain('€', main.TextContent);
        Assert.DoesNotContain('$', main.TextContent);
        Assert.Empty(main.QuerySelectorAll("a[href^='/account/'], form, .advertising-slot"));
    }

    [Theory]
    [InlineData("false", "false", HttpStatusCode.NotFound)]
    [InlineData("true", "false", HttpStatusCode.OK)]
    [InlineData("false", "true", HttpStatusCode.OK)]
    public async Task The_page_is_served_when_either_switch_is_on(string preLaunch, string billing, HttpStatusCode expected)
    {
        using var factory = new HostingWebApplicationFactory(
            fixture.ConnectionString,
            new Dictionary<string, string?> { ["Pages:Pricing:PreLaunchEnabled"] = preLaunch, ["Features:Billing"] = billing });
        using var client = factory.CreateClient();

        using var response = await client.GetAsync(new Uri("/pricing/", UriKind.Relative));

        Assert.Equal(expected, response.StatusCode);
    }
}
