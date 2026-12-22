using VirtualEconomyIndex.EndToEnd.PageSupport;
using VirtualEconomyIndex.EndToEnd.Shared;

namespace VirtualEconomyIndex.EndToEnd.Tools;

/// <summary>The Steam Market fee calculator (task TLS-007) with and without JavaScript.</summary>
[Collection("Site")]
[Trait("Category", "EndToEnd")]
public sealed class SteamFeeCalculatorEndToEndTests(SiteFixture site)
{
    [Fact]
    public Task The_form_calculates_the_actual_buyer_price() =>
        PageSmoke.RunAsync(site, "/cs2/tools/steam-fee-calculator/", async page =>
        {
            await page.Locator("main [name=amount]").FillAsync("0.45");
            await page.Locator(".calculator__inputs button[type=submit]").ClickAsync();
            await page.WaitForURLAsync("**/?mode=buyer-pays&amount=0.45&quantity=1");
            await page.Locator("output").GetByText("Actual buyer price").First.WaitForAsync();
            Assert.Contains("$0.39", await page.Locator("output").InnerTextAsync(), StringComparison.Ordinal);
        });
}
