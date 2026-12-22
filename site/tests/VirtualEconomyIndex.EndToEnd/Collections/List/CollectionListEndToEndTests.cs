using VirtualEconomyIndex.EndToEnd.PageSupport;
using VirtualEconomyIndex.EndToEnd.Shared;

namespace VirtualEconomyIndex.EndToEnd.Collections.List;

/// <summary>The list with and without JavaScript (task WEB-030, convention W12 c), on the sample data set.</summary>
[Collection("Site")]
[Trait("Category", "EndToEnd")]
public sealed class CollectionListEndToEndTests(SiteFixture site)
{
    [Fact]
    public Task The_list_shows_the_sample_data_and_links_to_it() => PageSmoke.RunAsync(site, "/cs2/collections/", async page =>
    {
        await page.Locator("table.data-table a[href='/cs2/collections/the-kilowatt-collection/']").ClickAsync();
        await page.WaitForURLAsync("**/cs2/collections/the-kilowatt-collection/");
    });
}
