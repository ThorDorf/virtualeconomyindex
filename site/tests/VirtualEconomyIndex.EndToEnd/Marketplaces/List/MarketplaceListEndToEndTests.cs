using VirtualEconomyIndex.EndToEnd.PageSupport;
using VirtualEconomyIndex.EndToEnd.Shared;

namespace VirtualEconomyIndex.EndToEnd.Marketplaces.List;

/// <summary>The list with and without JavaScript (task WEB-035, convention W12 c), on the sample data set.</summary>
[Collection("Site")]
[Trait("Category", "EndToEnd")]
public sealed class MarketplaceListEndToEndTests(SiteFixture site)
{
    [Fact]
    public Task The_list_shows_the_sample_data_and_links_to_it() => PageSmoke.RunAsync(site, "/marketplaces/", async page =>
    {
        var row = page.Locator("table.data-table tbody tr").Filter(new() { HasText = "Skinport" });
        Assert.Equal(1, await row.CountAsync());
        await row.Locator("a[href='/marketplaces/skinport/']").ClickAsync();
        await page.WaitForURLAsync("**/marketplaces/skinport/");
    });
}
