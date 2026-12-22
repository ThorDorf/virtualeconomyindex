using VirtualEconomyIndex.EndToEnd.Methodology.Pages;
using VirtualEconomyIndex.EndToEnd.PageSupport;
using VirtualEconomyIndex.EndToEnd.Shared;

namespace VirtualEconomyIndex.EndToEnd.Tools;

/// <summary>The tool "What if you had bought it?" (task TLS-021) with the sample data, with and without JavaScript.</summary>
[Collection("Site")]
[Trait("Category", "EndToEnd")]
public sealed class WhatIfPurchaseTests(SiteFixture site, MethodologyPagesTests.SampleDataLoaded sampleDataLoaded) : IClassFixture<MethodologyPagesTests.SampleDataLoaded>
{
    [Fact]
    public async Task A_visitor_asks_and_gets_an_address_to_share()
    {
        Assert.True(sampleDataLoaded.Loaded, sampleDataLoaded.Output);

        await PageSmoke.RunAsync(site, "/cs2/tools/what-if-you-had-bought/", async page =>
        {
            await page.FillAsync("#item", "AK-47 | Redline");
            await page.FillAsync("#amount", "200");
            await page.ClickAsync("form.calculator button[type=submit]");

            await page.Locator("output", new() { HasText = "$200.00 spent on AK-47 | Redline" }).WaitForAsync();
            Assert.Contains("amount=200", page.Url, StringComparison.Ordinal);
            Assert.True(await page.Locator("output .price-chart__line").CountAsync() > 0);
        });
    }
}
