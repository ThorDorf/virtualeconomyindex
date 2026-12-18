using Microsoft.Playwright;
using VirtualEconomyIndex.EndToEnd.Visual;

namespace VirtualEconomyIndex.EndToEnd.Components.Menu;

[Collection(StyleGuideSiteCollection.Name)]
[Trait("Category", "EndToEnd")]
public sealed class MenuBehaviourTests(StyleGuideSiteFixture site)
{
    private const string Path = "/style-guide/menu/";
    private const string ClosedMenu = "[data-style-guide-case='menu--closed'] details.menu";
    private const string OpenMenu = "[data-style-guide-case='menu--open'] details.menu";

    private static async Task<IPage> OpenPageAsync(IBrowserContext context)
    {
        var page = await context.NewPageAsync();
        await page.GotoAsync(Path);
        return page;
    }

    private static async Task<bool> IsOpenAsync(IPage page, string selector) =>
        await page.Locator(selector).EvaluateAsync<bool>("element => element.open");

    [Fact]
    public async Task Escape_closes_the_open_menu_and_returns_focus_to_its_summary()
    {
        await using var context = await site.NewContextAsync(bypassContentSecurityPolicy: true);
        var page = await OpenPageAsync(context);

        await page.Locator(ClosedMenu + " > summary").FocusAsync();
        await page.Keyboard.PressAsync("Enter");
        Assert.True(await IsOpenAsync(page, ClosedMenu));

        await page.Locator(ClosedMenu + " .menu__item").First.FocusAsync();
        await page.Keyboard.PressAsync("Escape");

        Assert.False(await IsOpenAsync(page, ClosedMenu));
        var focusedIsSummary = await page.EvaluateAsync<bool>(
            "selector => document.activeElement === document.querySelector(selector)", ClosedMenu + " > summary");
        Assert.True(focusedIsSummary);
    }

    [Fact]
    public async Task A_click_outside_closes_the_open_menu()
    {
        await using var context = await site.NewContextAsync(bypassContentSecurityPolicy: true);
        var page = await OpenPageAsync(context);
        Assert.True(await IsOpenAsync(page, OpenMenu));

        await page.Locator("h1").ClickAsync();

        Assert.False(await IsOpenAsync(page, OpenMenu));
    }

    [Fact]
    public async Task Opening_one_menu_closes_the_others()
    {
        await using var context = await site.NewContextAsync(bypassContentSecurityPolicy: true);
        var page = await OpenPageAsync(context);
        Assert.True(await IsOpenAsync(page, OpenMenu));

        await page.Locator(ClosedMenu + " > summary").ClickAsync();

        Assert.True(await IsOpenAsync(page, ClosedMenu));
        Assert.False(await IsOpenAsync(page, OpenMenu));
    }

    [Fact]
    public async Task Without_JavaScript_the_menu_opens_and_closes_by_its_summary()
    {
        await using var context = await site.NewContextAsync(javaScriptEnabled: false, bypassContentSecurityPolicy: true);
        var page = await OpenPageAsync(context);
        var panel = page.Locator(ClosedMenu + " .menu__panel");
        Assert.False(await panel.IsVisibleAsync());

        await page.Locator(ClosedMenu + " > summary").ClickAsync();
        Assert.True(await panel.IsVisibleAsync());

        await page.Locator(ClosedMenu + " > summary").ClickAsync();
        Assert.False(await panel.IsVisibleAsync());
    }
}
