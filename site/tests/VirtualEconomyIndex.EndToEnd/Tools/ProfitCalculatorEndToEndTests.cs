using VirtualEconomyIndex.EndToEnd.PageSupport;
using VirtualEconomyIndex.EndToEnd.Shared;

namespace VirtualEconomyIndex.EndToEnd.Tools;

/// <summary>The marketplace profit calculator (task TLS-011) with and without JavaScript.</summary>
[Collection("Site")]
[Trait("Category", "EndToEnd")]
public sealed class ProfitCalculatorEndToEndTests(SiteFixture site)
{
    [Fact]
    public Task Changed_prices_give_a_new_result() =>
        PageSmoke.RunAsync(site, "/cs2/tools/profit-calculator/", async page =>
        {
            await page.Locator("main [name=buy]").SelectOptionAsync("skinport");
            await page.Locator("main [name=sell]").SelectOptionAsync("steam-community-market");
            await page.Locator("main [name=buy-price]").FillAsync("0.50");
            await page.Locator("main [name=sell-price]").FillAsync("1.00");
            await page.Locator(".calculator__inputs button[type=submit]").ClickAsync();
            await page.Locator("output").GetByText("Steam Wallet balance").WaitForAsync();
            Assert.Contains("$0.88", await page.Locator("output").InnerTextAsync(), StringComparison.Ordinal);
        });
}
