using System.Net;
using AngleSharp.Html.Parser;
using Microsoft.AspNetCore.Mvc.Testing;
using VirtualEconomyIndex.Testing;
using VirtualEconomyIndex.Web.Tests.Hosting;
using VirtualEconomyIndex.Web.Tests.Pages.Support;

namespace VirtualEconomyIndex.Web.Tests.Pages.Marketplaces.Comparison;

/// <summary>Two marketplaces side by side against the sample database (task WEB-038).</summary>
[Collection(DatabaseCollection.Name)]
[Trait("Category", "Integration")]
public sealed class MarketplaceComparisonIntegrationTests(DatabaseFixture fixture)
{
    private const string Path = "/marketplaces/skinport-vs-waxpeer/";

    [Fact]
    public async Task The_comparison_is_a_public_page_with_two_stages_a_verdict_the_gaps_and_the_fees()
    {
        using var factory = new HostingWebApplicationFactory(fixture.ConnectionString);
        using var client = factory.CreateClient();

        using var response = await client.GetAsync(new Uri(Path, UriKind.Relative));
        var html = await response.Content.ReadAsStringAsync();

        PublicPageAssertions.AssertPublicPage(response, html, Path, "index, follow, max-image-preview:large", "public");
        var document = new HtmlParser().ParseDocument(html);
        Assert.Equal(["Skinport", "Waxpeer"], document.QuerySelectorAll(".stage-pair h2").Select(heading => heading.TextContent.Trim()));
        Assert.All(document.QuerySelectorAll(".stage-pair .price-display__value"), number => Assert.Matches(@"^\d+\.\d%$", number.TextContent));
        Assert.InRange(document.QuerySelectorAll("[data-verdict] li").Length, 1, 3);
        Assert.NotEmpty(document.QuerySelectorAll("#comparison-prices-heading ~ .price-history-table tbody tr"));
        Assert.NotEmpty(document.QuerySelectorAll("#comparison-fees-heading ~ * table tbody tr"));
        Assert.NotNull(document.QuerySelector("a[href='/marketplaces/skinport/']"));
        Assert.NotNull(document.QuerySelector("a[href='/marketplaces/waxpeer/']"));
    }

    [Fact]
    public async Task The_other_order_redirects_permanently()
    {
        using var factory = new HostingWebApplicationFactory(fixture.ConnectionString);
        using var client = factory.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });

        using var response = await client.GetAsync(new Uri("/marketplaces/waxpeer-vs-skinport/", UriKind.Relative));

        Assert.Equal(HttpStatusCode.MovedPermanently, response.StatusCode);
        Assert.Equal(Path, response.Headers.Location!.OriginalString);
    }

    [Theory]
    [InlineData("/marketplaces/skinport-vs-skinport/")]
    [InlineData("/marketplaces/no-such-marketplace-vs-skinport/")]
    public async Task The_same_or_an_unknown_marketplace_is_a_404(string path)
    {
        using var factory = new HostingWebApplicationFactory(fixture.ConnectionString);
        using var client = factory.CreateClient();

        using var response = await client.GetAsync(new Uri(path, UriKind.Relative));

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task A_pair_with_too_few_shared_items_stays_out_of_search_engines()
    {
        using var factory = new HostingWebApplicationFactory(
            fixture.ConnectionString,
            additionalSettings: new Dictionary<string, string?> { ["MarketplaceProfilePage:MinimumSharedItemCount"] = "100000" });
        using var client = factory.CreateClient();

        var document = await new HtmlParser().ParseDocumentAsync(await client.GetStringAsync(new Uri(Path, UriKind.Relative)));

        Assert.StartsWith("noindex", document.QuerySelector("meta[name='robots']")!.GetAttribute("content"), StringComparison.Ordinal);
    }
}
