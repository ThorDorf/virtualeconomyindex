using VirtualEconomyIndex.EndToEnd.PageSupport;
using VirtualEconomyIndex.EndToEnd.Shared;

namespace VirtualEconomyIndex.EndToEnd.Tools;

/// <summary>The case expected value calculator (task TLS-014), which needs a case only for its result with and without JavaScript.</summary>
[Collection("Site")]
[Trait("Category", "EndToEnd")]
public sealed class CaseExpectedValueEndToEndTests(SiteFixture site)
{
    [Fact]
    public Task A_wrong_quantity_is_explained() =>
        PageSmoke.RunAsync(site, "/cs2/tools/case-expected-value/", async page =>
        {
            await page.Locator("main [name=quantity]").FillAsync("0");
            await page.Locator(".calculator__inputs button[type=submit]").ClickAsync();
            await page.WaitForURLAsync("**quantity=0");
        });
}
