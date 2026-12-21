using VirtualEconomyIndex.EndToEnd.PageSupport;
using VirtualEconomyIndex.EndToEnd.Shared;

namespace VirtualEconomyIndex.EndToEnd.Games.Hub;

/// <summary>The game hub with and without JavaScript (task WEB-017 step 5, convention W12 c).</summary>
[Collection("Site")]
[Trait("Category", "EndToEnd")]
public sealed class GameHubEndToEndTests(SiteFixture site)
{
    [Fact]
    public async Task The_hub_shows_the_heading_a_category_card_and_the_index_chart()
    {
        await SampleDataSeed.LoadAsync();

        await PageSmoke.RunAsync(site, "/cs2/", async page =>
        {
            Assert.Equal("Counter-Strike 2 skin prices", (await page.Locator("h1").InnerTextAsync()).Trim());
            Assert.True(await page.Locator("main a[href='/cs2/rifles/']").CountAsync() >= 1, "The card that links to the rifles is missing.");
            Assert.True(await page.Locator("main .index-chart svg").First.IsVisibleAsync(), "The index chart is not visible.");
        });
    }
}
