using Microsoft.Playwright;
using VirtualEconomyIndex.EndToEnd.Visual;

namespace VirtualEconomyIndex.EndToEnd.Components.CalculatorLayout;

[Collection(StyleGuideSiteCollection.Name)]
[Trait("Category", "EndToEnd")]
public sealed class CalculatorLayoutBehaviourTests(StyleGuideSiteFixture site)
{
    private const string Path = "/style-guide/calculator-layout/";
    private const string Case = "[data-style-guide-case='calculator-layout--desktop']";
    private const string Input = Case + " input[name=DesktopAmount]";
    private const string Results = Case + " output.calculator__results";
    private const string CopyLink = Case + " button[data-enhance=copy-link]";

    private static async Task<IPage> OpenPageAsync(IBrowserContext context)
    {
        var page = await context.NewPageAsync();
        await page.GotoAsync(Path);
        return page;
    }

    private static Task WaitForResultAsync(IPage page, string text) =>
        Assertions.Expect(page.Locator(Results)).ToContainTextAsync(text);

    [Fact]
    public async Task Typing_recalculates_the_result_and_updates_the_address_without_loading_a_page()
    {
        await using var context = await site.NewContextAsync(bypassContentSecurityPolicy: true);
        var page = await OpenPageAsync(context);
        await page.EvaluateAsync("() => { window.sameDocument = true; }");

        await page.Locator(Input).FillAsync("4");

        await WaitForResultAsync(page, "$40.00");
        Assert.Contains("DesktopAmount=4", page.Url, StringComparison.Ordinal);
        Assert.True(await page.EvaluateAsync<bool>("() => window.sameDocument === true"));
        Assert.Null(await page.Locator(Results).GetAttributeAsync("aria-busy"));
    }

    [Fact]
    public async Task A_failed_request_submits_the_form()
    {
        await using var context = await site.NewContextAsync(bypassContentSecurityPolicy: true);
        var page = await OpenPageAsync(context);
        await page.RouteAsync("**/*DesktopAmount=*", route =>
            route.Request.ResourceType == "fetch" ? route.AbortAsync() : route.ContinueAsync());

        await page.Locator(Input).FillAsync("4");

        await page.WaitForURLAsync(address => address.Contains("DesktopAmount=4", StringComparison.Ordinal));
        await WaitForResultAsync(page, "$40.00");
    }

    [Fact]
    public async Task The_copy_link_button_copies_the_address_and_says_so_for_a_short_time()
    {
        await using var context = await site.NewContextAsync(bypassContentSecurityPolicy: true);
        await context.GrantPermissionsAsync(["clipboard-read", "clipboard-write"]);
        var page = await OpenPageAsync(context);
        var button = page.Locator(CopyLink);
        await page.Locator(Input).FillAsync("4");
        await WaitForResultAsync(page, "$40.00");

        await button.ClickAsync();

        await Assertions.Expect(button).ToHaveTextAsync("Link copied");
        Assert.Equal(page.Url, await page.EvaluateAsync<string>("() => navigator.clipboard.readText()"));
        await Assertions.Expect(button).ToHaveTextAsync("Copy link");
    }

    [Fact]
    public async Task Without_JavaScript_the_form_submits_by_get_and_the_copy_link_button_stays_hidden()
    {
        await using var context = await site.NewContextAsync(javaScriptEnabled: false, bypassContentSecurityPolicy: true);
        var page = await OpenPageAsync(context);
        Assert.False(await page.Locator(CopyLink).IsVisibleAsync());

        await page.Locator(Input).FillAsync("4");
        await page.Locator(Case + " button[type=submit]").ClickAsync();

        await page.WaitForURLAsync(address => address.Contains("DesktopAmount=4", StringComparison.Ordinal));
        await WaitForResultAsync(page, "$40.00");
    }
}
