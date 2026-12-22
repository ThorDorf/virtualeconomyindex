using System.Net;
using AngleSharp.Html.Parser;
using VirtualEconomyIndex.Testing;
using VirtualEconomyIndex.Web.Tests.Hosting;
using VirtualEconomyIndex.Web.Tests.Pages.Support;

namespace VirtualEconomyIndex.Web.Tests.Pages.Marketplaces.Profile;

/// <summary>The marketplace profile against the sample database (task WEB-036, convention W12 b).</summary>
[Collection(DatabaseCollection.Name)]
[Trait("Category", "Integration")]
public sealed class MarketplaceProfileIntegrationTests(DatabaseFixture fixture)
{
    private const string SkinportPath = "/marketplaces/skinport/";

    [Fact]
    public async Task The_profile_is_a_public_page_with_a_stage_a_fee_table_and_no_review_markup()
    {
        using var factory = new HostingWebApplicationFactory(fixture.ConnectionString);
        using var client = factory.CreateClient();

        using var response = await client.GetAsync(new Uri(SkinportPath, UriKind.Relative));
        var html = await response.Content.ReadAsStringAsync();

        PublicPageAssertions.AssertPublicPage(response, html, SkinportPath, "index, follow, max-image-preview:large", "public");
        var document = new HtmlParser().ParseDocument(html);
        Assert.Equal("Skinport", document.QuerySelector("h1")!.TextContent.Trim());
        Assert.Matches(@"^\d+\.\d%$", document.QuerySelector("[data-stage] .price-display__value")!.TextContent);
        Assert.NotNull(document.QuerySelector(".share-bars a[href='/marketplaces/skinport-vs-waxpeer/']"));
        Assert.NotEmpty(document.QuerySelectorAll("#marketplace-cheapest-heading ~ ul > li"));
        Assert.Contains("Counter-Strike 2", document.QuerySelector("dl.statistic-grid")!.TextContent, StringComparison.Ordinal);
        Assert.Equal(4, document.QuerySelectorAll("#marketplace-fees-heading ~ * table tbody tr").Length);
        Assert.Contains("Visit Skinport", html, StringComparison.Ordinal);
        Assert.DoesNotContain("FAQPage", html, StringComparison.Ordinal);
        Assert.DoesNotContain("\"Review\"", html, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("Rating", html, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("/marketplaces/no-such-marketplace/")]
    [InlineData("/marketplaces/skinport/?range=1-year")]
    public async Task An_unknown_marketplace_or_range_is_a_404(string path)
    {
        using var factory = new HostingWebApplicationFactory(fixture.ConnectionString);
        using var client = factory.CreateClient();

        using var response = await client.GetAsync(new Uri(path, UriKind.Relative));

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }
}
