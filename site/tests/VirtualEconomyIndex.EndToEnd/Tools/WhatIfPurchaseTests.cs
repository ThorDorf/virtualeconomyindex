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
            await page.ClickAsync(".what-if__form button[type=submit]");

            await page.Locator(".item-stage__lead", new() { HasText = "$200.00 spent on" }).WaitForAsync();
            Assert.Contains("AK-47 | Redline", await page.Locator("h1").InnerTextAsync(), StringComparison.Ordinal);
            Assert.Contains("amount=200", page.Url, StringComparison.Ordinal);
            Assert.True(await page.Locator("output .stage-graph__line").CountAsync() > 0);
        });
    }

    [Fact]
    public async Task A_wrong_field_gets_its_message_while_typing_and_the_answer_stays()
    {
        Assert.True(sampleDataLoaded.Loaded, sampleDataLoaded.Output);

        var page = await site.NewPageAsync();
        await page.GotoAsync("/cs2/tools/what-if-you-had-bought/");
        await page.FillAsync("#item", "AK-47 | Redline");
        await page.Locator("h1", new() { HasText = "Redline" }).WaitForAsync();

        await page.FillAsync("#amount", "abc");
        await page.Locator("#amount-error").WaitForAsync();
        Assert.Equal("true", await page.GetAttributeAsync("#amount", "aria-invalid"));
        Assert.Contains("amount-error", await page.GetAttributeAsync("#amount", "aria-describedby"), StringComparison.Ordinal);
        Assert.Contains("Redline", await page.InnerTextAsync("h1"), StringComparison.Ordinal);

        await page.FillAsync("#amount", "300");
        await page.Locator(".item-stage__lead", new() { HasText = "$300.00 spent on" }).WaitForAsync();
        Assert.Equal(0, await page.Locator("#amount-error").CountAsync());
        Assert.Null(await page.GetAttributeAsync("#amount", "aria-invalid"));

        // The new graph answers the pointer as the first one did.
        await page.Locator(".stage-graph").HoverAsync(new() { Force = true });
        await page.Locator("[data-stage][data-reading]").WaitForAsync();
    }

    [Fact]
    public async Task An_address_with_a_wrong_item_recovers_while_typing()
    {
        Assert.True(sampleDataLoaded.Loaded, sampleDataLoaded.Output);

        var page = await site.NewPageAsync();
        await page.GotoAsync("/cs2/tools/what-if-you-had-bought/?item=nothing");
        Assert.Equal(1, await page.Locator(".what-if__errors").CountAsync());

        await page.FillAsync("#item", "AK-47 | Redline");
        await page.Locator("h1", new() { HasText = "Redline" }).WaitForAsync();
        Assert.Equal(0, await page.Locator(".what-if__errors, #item-error").CountAsync());
        await page.Locator(".stage-graph").HoverAsync(new() { Force = true });
        await page.Locator("[data-stage][data-reading]").WaitForAsync();
    }
}
