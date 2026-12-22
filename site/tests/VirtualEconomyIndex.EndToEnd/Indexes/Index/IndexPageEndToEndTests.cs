using VirtualEconomyIndex.EndToEnd.Games.Hub;
using VirtualEconomyIndex.EndToEnd.PageSupport;
using VirtualEconomyIndex.EndToEnd.Shared;

namespace VirtualEconomyIndex.EndToEnd.Indexes.Index;

/// <summary>
/// The index page with and without JavaScript (task WEB-040 step 4, convention W12 c). The address of the index comes from
/// the chart of the game hub, so no slug is written here.
/// </summary>
[Collection("Site")]
[Trait("Category", "EndToEnd")]
public sealed class IndexPageEndToEndTests(SiteFixture site)
{
    [Fact]
    public async Task The_index_shows_its_value_the_chart_with_its_data_the_constituents_and_the_citation()
    {
        await SampleDataSeed.LoadAsync();
        var path = await ReadFirstIndexPathAsync();

        await PageSmoke.RunAsync(site, path, async page =>
        {
            Assert.Matches(@"^[\d,]+\.\d{2}$", (await page.Locator("[data-stage] .price-display__value").InnerTextAsync()).Trim());
            Assert.True(await page.Locator("[data-stage] svg").First.IsVisibleAsync(), "The index chart is not visible.");
            Assert.True(await page.Locator("#figures-heading ~ .price-history-table tbody tr").CountAsync() >= 2, "The chart has no data table.");
            Assert.True(await page.Locator("#constituents tbody a[href*='/items/']").CountAsync() >= 1, "No constituent links to an item.");
            Assert.StartsWith("Virtual Economy Index, ", await page.Locator("[data-citation]").InnerTextAsync(), StringComparison.Ordinal);
        });
    }

    private async Task<string> ReadFirstIndexPathAsync()
    {
        var page = await site.NewPageAsync(javaScriptEnabled: false);
        try
        {
            await page.GotoAsync("/cs2/");
            var address = await page.Locator("main a[href^='/indexes/']:not([href='/indexes/'])").First.GetAttributeAsync("href");
            Assert.False(string.IsNullOrEmpty(address), "The game hub links to no index.");
            return address!.Split('#')[0];
        }
        finally
        {
            await page.Context.CloseAsync();
        }
    }
}
