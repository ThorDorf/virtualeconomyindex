using VirtualEconomyIndex.EndToEnd.PageSupport;
using VirtualEconomyIndex.EndToEnd.Shared;

namespace VirtualEconomyIndex.EndToEnd.Games.Hub;

/// <summary>The game hub with and without JavaScript (task WEB-017 step 5, convention W12 c).</summary>
[Collection("Site")]
[Trait("Category", "EndToEnd")]
public sealed class GameHubEndToEndTests(SiteFixture site)
{
    [Fact]
    public async Task The_hub_shows_the_heading_a_category_and_the_line_of_the_index()
    {
        await SampleDataSeed.LoadAsync();

        await PageSmoke.RunAsync(site, "/cs2/", async page =>
        {
            Assert.Equal("Counter-Strike 2 skin prices", (await page.Locator("h1").InnerTextAsync()).Trim());
            Assert.True(await page.Locator("main a[href='/cs2/rifles/']").CountAsync() >= 1, "The card that links to the rifles is missing.");
            Assert.True(await page.Locator("main .stage-graph svg").First.IsVisibleAsync(), "The line of the index is not visible.");
        });
    }
}
