using VirtualEconomyIndex.EndToEnd.PageSupport;
using VirtualEconomyIndex.EndToEnd.Shared;

namespace VirtualEconomyIndex.EndToEnd.Play.HigherOrLower;

/// <summary>
/// The smoke run of the "Higher or lower" page (WEB-060). The sample data has no pictures, so the page may say that there is
/// no round; the round itself is played in <c>HigherOrLowerPageTests</c>.
/// </summary>
[Collection("Site")]
[Trait("Category", "EndToEnd")]
public sealed class HigherOrLowerEndToEndTests(SiteFixture site)
{
    [Fact]
    public async Task The_page_loads_with_and_without_JavaScript()
    {
        await PageSmoke.RunAsync(site, "/play/higher-or-lower/", async page =>
            Assert.Equal("Higher or lower", (await page.Locator("h1").InnerTextAsync()).Trim()));
    }
}
