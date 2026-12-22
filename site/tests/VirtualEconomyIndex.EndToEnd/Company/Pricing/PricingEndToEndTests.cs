using VirtualEconomyIndex.EndToEnd.PageSupport;
using VirtualEconomyIndex.EndToEnd.Shared;

namespace VirtualEconomyIndex.EndToEnd.Company.Pricing;

/// <summary>The pricing page with and without JavaScript (task WEB-053 step 5).</summary>
[Collection("Site")]
[Trait("Category", "EndToEnd")]
public sealed class PricingEndToEndTests(SiteFixture site)
{
    [Fact]
    public async Task The_page_shows_the_heading_and_the_introduction_and_is_not_indexed()
    {
        await PageSmoke.RunAsync(site, "/pricing/", async page =>
        {
            Assert.Equal("Pricing", (await page.Locator("h1").InnerTextAsync()).Trim());
            Assert.Contains("free", await page.Locator("main").InnerTextAsync(), StringComparison.Ordinal);
            Assert.Equal("noindex, follow", await page.Locator("meta[name=robots]").GetAttributeAsync("content"));
        });
    }
}
