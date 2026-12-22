using VirtualEconomyIndex.EndToEnd.PageSupport;
using VirtualEconomyIndex.EndToEnd.Shared;

namespace VirtualEconomyIndex.EndToEnd.Containers.List;

/// <summary>The list with and without JavaScript (task WEB-026, convention W12 c), on the sample data set.</summary>
[Collection("Site")]
[Trait("Category", "EndToEnd")]
public sealed class CaseListEndToEndTests(SiteFixture site)
{
    [Fact]
    public Task The_list_shows_the_sample_data_and_links_to_it() => PageSmoke.RunAsync(site, "/cs2/cases/", async page =>
    {
        var row = page.Locator("table.data-table tbody tr").Filter(new() { HasText = "Kilowatt Case" });
        Assert.Contains("$", await row.InnerTextAsync(), StringComparison.Ordinal);
        await row.Locator("a[href='/cs2/cases/kilowatt-case/']").ClickAsync();
        await page.WaitForURLAsync("**/cs2/cases/kilowatt-case/");
    });
}
