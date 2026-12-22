using System.Net;
using AngleSharp.Html.Parser;
using Microsoft.Extensions.DependencyInjection;
using VirtualEconomyIndex.Testing;
using VirtualEconomyIndex.Web.Tests.Hosting;
using VirtualEconomyIndex.Web.Tests.Pages.Support;

namespace VirtualEconomyIndex.Web.Tests.Pages.Containers.Case;

/// <summary>The case page against the sample database (task WEB-027 step 5, convention W12 b).</summary>
[Collection(DatabaseCollection.Name)]
[Trait("Category", "Integration")]
public sealed class CasePageIntegrationTests(DatabaseFixture fixture)
{
    private const string KilowattPath = "/cs2/cases/kilowatt-case/";

    [Fact]
    public async Task The_case_page_is_a_public_page_with_price_expected_value_and_marketplaces_and_no_product_node()
    {
        using var factory = new HostingWebApplicationFactory(fixture.ConnectionString);
        using var client = factory.CreateClient();

        using var response = await client.GetAsync(new Uri(KilowattPath, UriKind.Relative));
        var html = await response.Content.ReadAsStringAsync();

        PublicPageAssertions.AssertPublicPage(response, html, KilowattPath, "index, follow, max-image-preview:large", "public");
        var document = new HtmlParser().ParseDocument(html);
        Assert.Equal("Kilowatt Case", document.QuerySelector("h1")!.TextContent.Trim());
        Assert.NotNull(document.QuerySelector("[data-stage] .price-display--large .price-display__value"));
        Assert.NotEmpty(document.QuerySelectorAll(".marketplace-comparison-table tbody tr"));
        // The sentence stands with the label: always when a link earns a commission, never without one.
        Assert.Equal(document.QuerySelector(".affiliate-label") is not null, document.QuerySelector("p.affiliate-disclosure") is not null);
        Assert.Equal(
            ["Rare Special Item", "Covert", "Classified", "Restricted", "Mil-Spec"],
            document.QuerySelectorAll(".case-contents__tier h3").Select(heading => heading.TextContent.Trim()));
        Assert.NotEmpty(document.QuerySelectorAll(".case-contents a.item-card__link[href^='/cs2/items/']"));
        Assert.All(document.QuerySelectorAll(".marketplace-comparison-table a.button"), link => Assert.StartsWith("/go/", link.GetAttribute("href"), StringComparison.Ordinal));
        // The calculator page is not built, so nothing links to it; the button leads to the cheapest offer.
        Assert.DoesNotContain("/tools/case-expected-value/", html, StringComparison.Ordinal);
        Assert.StartsWith("/go/", document.QuerySelector("a.item-stage__button")!.GetAttribute("href"), StringComparison.Ordinal);
        Assert.NotNull(document.QuerySelector("[data-stage] .stage-graph"));
        Assert.NotEmpty(document.QuerySelectorAll("section[aria-labelledby=related-cases-heading] a.item-card__link[href^='/cs2/cases/']"));
        Assert.DoesNotContain("\"Product\"", html, StringComparison.Ordinal);
        Assert.DoesNotContain("open now", html, StringComparison.OrdinalIgnoreCase);
    }

    [Theory]
    [InlineData("/cs2/cases/no-such-case/")]
    [InlineData("/cs2/cases/ak-47-redline/")]
    [InlineData("/cs2/cases/kilowatt-case/?range=1-year")]
    public async Task An_unknown_case_an_item_that_is_no_container_or_an_unknown_range_is_a_404(string path)
    {
        using var factory = new HostingWebApplicationFactory(fixture.ConnectionString);
        using var client = factory.CreateClient();

        using var response = await client.GetAsync(new Uri(path, UriKind.Relative));

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }
}
