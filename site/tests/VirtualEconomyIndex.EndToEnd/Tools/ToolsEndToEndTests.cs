using Microsoft.Playwright;
using VirtualEconomyIndex.EndToEnd.Methodology.Pages;
using VirtualEconomyIndex.EndToEnd.PageSupport;
using VirtualEconomyIndex.EndToEnd.Shared;

namespace VirtualEconomyIndex.EndToEnd.Tools;

/// <summary>Every tool with the sample data, used by taps and sliders only, with and without JavaScript.</summary>
[Collection("Site")]
[Trait("Category", "EndToEnd")]
public sealed class ToolsEndToEndTests(SiteFixture site, MethodologyPagesTests.SampleDataLoaded sampleDataLoaded) : IClassFixture<MethodologyPagesTests.SampleDataLoaded>
{
    private const string Answer = ".tool__value";

    [Fact]
    public Task A_moved_price_changes_what_the_seller_keeps() =>
        RunAsync("/cs2/tools/steam-fee-calculator/?amount=1.00", async page =>
        {
            Assert.Equal("$0.88", await page.InnerTextAsync(Answer));
            await MoveAsync(page, "#amount-at", 0);
            await Assertions.Expect(page.Locator(Answer)).ToHaveTextAsync("$0.01");
            await page.WaitForURLAsync("**amount=0.03");
        });

    [Fact]
    public Task A_moved_float_changes_the_wear() =>
        RunAsync("/cs2/tools/float-ranges/?item=ak-47-redline", async page =>
        {
            await MoveAsync(page, "#float", 0.2);
            await Assertions.Expect(page.Locator("#tool-answer")).ToContainTextAsync("Field-Tested");
            await page.Locator("#tool-results .tool-rows__line", new() { HasText = "Well-Worn" }).ClickAsync();
            await Assertions.Expect(page.Locator("#tool-answer")).ToContainTextAsync("Well-Worn");
        });

    [Fact]
    public Task A_tapped_skin_goes_into_the_contract() =>
        RunAsync("/cs2/tools/trade-up-calculator/?i1=p90-trigon.field-tested:0.2::10", async page =>
        {
            await Assertions.Expect(page.Locator(".trade-up__slot")).ToHaveCountAsync(10);
            await page.Locator("[id^='pick-']:not([aria-current])").First.ClickAsync();
            await Assertions.Expect(page.Locator(".trade-up__count")).ToHaveTextAsync(["9", "1"]);
            await Assertions.Expect(page.Locator("#tool-results")).ToContainTextAsync("AK-47");
        });

    [Fact]
    public Task Another_amount_and_day_give_another_answer() =>
        RunAsync("/cs2/tools/what-if-you-had-bought/?item=ak-47-redline", async page =>
        {
            await page.Locator("#tool-results a", new() { HasText = "$1,000" }).ClickAsync();
            await Assertions.Expect(page.Locator("#tool-answer")).ToContainTextAsync("$1,000.00 spent on");
            await page.WaitForURLAsync("**amount=1000.00");
            Assert.True(await page.Locator(".tool-graph .stage-graph__line").CountAsync() > 0);
        });

    [Fact]
    public Task Ten_openings_cost_ten_times_as_much() =>
        RunAsync("/cs2/tools/case-expected-value/?case=kilowatt-case", async page =>
        {
            await page.Locator("#tool-openings a", new() { HasTextString = "Open 10" }).First.ClickAsync();
            await Assertions.Expect(page.Locator("#tool-answer")).ToContainTextAsync("10 openings");
        });

    [Fact]
    public Task The_profit_calculator_and_the_overview_open() =>
        RunAsync("/cs2/tools/", async page =>
        {
            await page.ClickAsync("a.tool-card[href='/cs2/tools/profit-calculator/']");
            await page.Locator(".tool__strip").WaitForAsync();
        });

    private Task RunAsync(string path, Func<IPage, Task> steps)
    {
        Assert.True(sampleDataLoaded.Loaded, sampleDataLoaded.Output);
        return PageSmoke.RunAsync(site, path, steps);
    }

    /// <summary>Sets a slider as a hand does, and sends the form where no script does it.</summary>
    private static async Task MoveAsync(IPage page, string slider, double value)
    {
        await page.Locator(slider).FillAsync(value.ToString(System.Globalization.CultureInfo.InvariantCulture));
        var button = page.Locator("#tool-form button[type=submit]");
        if (await button.IsVisibleAsync())
        {
            await button.ClickAsync();
        }
    }
}
