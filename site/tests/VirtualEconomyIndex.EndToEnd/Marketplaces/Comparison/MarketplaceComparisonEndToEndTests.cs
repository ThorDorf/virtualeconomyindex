using VirtualEconomyIndex.EndToEnd.PageSupport;
using VirtualEconomyIndex.EndToEnd.Shared;

namespace VirtualEconomyIndex.EndToEnd.Marketplaces.Comparison;

/// <summary>Two marketplaces side by side, with and without JavaScript (task WEB-038).</summary>
[Collection("Site")]
[Trait("Category", "EndToEnd")]
public sealed class MarketplaceComparisonEndToEndTests(SiteFixture site)
{
    [Fact]
    public Task The_comparison_shows_both_marketplaces_and_the_fees() =>
        PageSmoke.RunAsync(site, "/marketplaces/skinport-vs-waxpeer/", async page =>
        {
            Assert.Equal(2, await page.Locator(".stage-pair [data-stage]").CountAsync());
            Assert.True(await page.Locator("#comparison-fees-heading").IsVisibleAsync(), "The fees are not visible.");
        });
}
