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

    [Fact]
    public async Task A_tile_of_the_market_map_opens_the_item_beside_the_map_and_escape_leads_back()
    {
        await SampleDataSeed.LoadAsync();
        var page = await site.NewPageAsync();
        await page.GotoAsync("/cs2/");
        var tile = page.Locator(".market-map__tile").First;
        var panel = page.Locator(".item-panel");

        await tile.ClickAsync();
        await panel.Locator(".stage-graph__plot").WaitForAsync();
        var first = await panel.Locator("h1").InnerTextAsync();
        Assert.Equal(await tile.GetAttributeAsync("href"), await panel.Locator("[data-panel-page]").EvaluateAsync<string>("link => link.pathname"));

        await panel.Locator("[data-panel-step='1']").ClickAsync();
        await page.WaitForFunctionAsync("name => document.querySelector('.item-panel h1')?.innerText !== name", first);

        await page.Keyboard.PressAsync("Escape");
        await panel.WaitForAsync(new() { State = Microsoft.Playwright.WaitForSelectorState.Hidden });
        Assert.EndsWith("/cs2/", page.Url, StringComparison.Ordinal);
        await page.Context.CloseAsync();
    }
}
