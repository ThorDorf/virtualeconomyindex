using VirtualEconomyIndex.EndToEnd.PageSupport;
using VirtualEconomyIndex.EndToEnd.Shared;

namespace VirtualEconomyIndex.EndToEnd.Tools;

/// <summary>The float ranges page (task TLS-008) with and without JavaScript.</summary>
[Collection("Site")]
[Trait("Category", "EndToEnd")]
public sealed class FloatRangesEndToEndTests(SiteFixture site)
{
    [Fact]
    public Task A_float_is_looked_up_in_a_range() =>
        PageSmoke.RunAsync(site, "/cs2/tools/float-ranges/", async page =>
        {
            await page.Locator("main [name=minimum]").FillAsync("0.10");
            await page.Locator("main [name=maximum]").FillAsync("0.70");
            await page.Locator("main [name=float]").FillAsync("0.15");
            await page.Locator(".calculator__inputs button[type=submit]").ClickAsync();
            await page.Locator("output").GetByText("A float of 0.1500 is").WaitForAsync();
            Assert.Equal(4, await page.Locator("output tbody tr").CountAsync());
        });

    [Fact]
    public Task A_skin_fills_in_its_range_and_prices() =>
        PageSmoke.RunAsync(site, "/cs2/tools/float-ranges/", async page =>
        {
            await page.Locator("main [name=item]").FillAsync("ak-47-redline");
            await page.Locator(".calculator__inputs button[type=submit]").ClickAsync();
            await page.Locator("output a[href='/cs2/items/ak-47-redline/']").WaitForAsync();
            Assert.Contains("$31.65", await page.Locator("output tbody").InnerTextAsync(), StringComparison.Ordinal);
        });
}
