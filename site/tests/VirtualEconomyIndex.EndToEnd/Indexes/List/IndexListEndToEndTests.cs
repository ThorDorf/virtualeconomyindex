using VirtualEconomyIndex.EndToEnd.PageSupport;
using VirtualEconomyIndex.EndToEnd.Shared;

namespace VirtualEconomyIndex.EndToEnd.Indexes.List;

/// <summary>The list with and without JavaScript (task WEB-039, convention W12 c), on the sample data set.</summary>
[Collection("Site")]
[Trait("Category", "EndToEnd")]
public sealed class IndexListEndToEndTests(SiteFixture site)
{
    [Fact]
    public Task The_list_shows_the_sample_data_and_links_to_it() => PageSmoke.RunAsync(site, "/indexes/", async page =>
    {
        var link = page.Locator("table.data-table tbody th a").First;
        var target = await link.GetAttributeAsync("href");
        await link.ClickAsync();
        await page.WaitForURLAsync("**" + target);
    });
}
