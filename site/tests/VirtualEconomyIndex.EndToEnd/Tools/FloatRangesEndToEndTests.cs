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
            await page.Locator("output").GetByText("Float 0.1500 is Field-Tested").WaitForAsync();
            Assert.Equal(4, await page.Locator("output tbody tr").CountAsync());
        });
}
