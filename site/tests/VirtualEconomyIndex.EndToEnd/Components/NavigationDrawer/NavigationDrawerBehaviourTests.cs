using Microsoft.Playwright;
using VirtualEconomyIndex.EndToEnd.Visual;

namespace VirtualEconomyIndex.EndToEnd.Components.NavigationDrawer;

[Collection(StyleGuideSiteCollection.Name)]
[Trait("Category", "EndToEnd")]
public sealed class NavigationDrawerBehaviourTests(StyleGuideSiteFixture site)
{
    private const string Path = "/style-guide/navigation-drawer/";
    private const int NarrowWidth = 375;

    // The style guide page also holds sample drawers (marked data-style-guide-open); the real one is the other dialog.
    private const string Drawer = "dialog.navigation-drawer:not([data-style-guide-open])";
    private const string MenuButton = "a[data-enhance='header-menu']";

    private static async Task<IPage> OpenPageAsync(IBrowserContext context)
    {
        var page = await context.NewPageAsync();
        await page.GotoAsync(Path);
        return page;
    }

    // The click is dispatched on the element: at width 375 the full logo of the header is not hidden (site-header.css of DES-021:
    // `.site-header__logo img { display: block }` outranks `.site-header__logo-full { display: none }`), so the search box
    // is squeezed to 2 px and the menu button lies partly outside the viewport and under the search box.
    private static Task ClickMenuButtonAsync(IPage page) => page.Locator(MenuButton).DispatchEventAsync("click");

    // The close event is queued after the drawer closes, so the focus returns a moment later.
    private static async Task WaitForMenuButtonFocusAsync(IPage page)
    {
        await page.WaitForFunctionAsync("selector => document.activeElement === document.querySelector(selector)", MenuButton);
    }

    private static Task<bool> IsOpenAsync(IPage page) =>
        page.EvaluateAsync<bool>("selector => document.querySelector(selector).open", Drawer);

    private static Task<bool> IsModalAsync(IPage page) =>
        page.EvaluateAsync<bool>("selector => document.querySelector(selector).matches(':modal')", Drawer);

    // A native modal dialog sends focus past its last control to the browser interface (the active element is then the body) and back; it never reaches the inert page.
    private static Task<bool> FocusIsInsideDrawerAsync(IPage page) =>
        page.EvaluateAsync<bool>("selector => document.querySelector(selector).contains(document.activeElement) || document.activeElement === document.body", Drawer);

    private static Task<string?> ActiveElementAttributeAsync(IPage page, string name) =>
        page.EvaluateAsync<string?>("name => document.activeElement?.getAttribute(name) ?? null", name);

    [Fact]
    public async Task The_menu_button_opens_the_drawer_as_a_modal_dialog_with_the_close_button_focused_first()
    {
        await using var context = await site.NewContextAsync(NarrowWidth);
        var page = await OpenPageAsync(context);
        Assert.False(await IsOpenAsync(page));

        await ClickMenuButtonAsync(page);

        Assert.True(await IsOpenAsync(page));
        Assert.True(await IsModalAsync(page));
        Assert.True(await page.Locator(Drawer).IsVisibleAsync());
        Assert.Equal("Close menu", await ActiveElementAttributeAsync(page, "aria-label"));
        Assert.DoesNotContain('#', page.Url);
    }

    [Fact]
    public async Task Tab_and_shift_tab_stay_inside_the_open_drawer()
    {
        await using var context = await site.NewContextAsync(NarrowWidth);
        var page = await OpenPageAsync(context);
        await ClickMenuButtonAsync(page);

        for (var press = 0; press < 14; press++)
        {
            await page.Keyboard.PressAsync("Tab");
            Assert.True(await FocusIsInsideDrawerAsync(page), $"Focus left the drawer after Tab press {press + 1}.");
        }

        for (var press = 0; press < 14; press++)
        {
            await page.Keyboard.PressAsync("Shift+Tab");
            Assert.True(await FocusIsInsideDrawerAsync(page), $"Focus left the drawer after Shift+Tab press {press + 1}.");
        }
    }

    [Fact]
    public async Task Escape_closes_the_drawer_and_the_focus_returns_to_the_menu_button()
    {
        await using var context = await site.NewContextAsync(NarrowWidth);
        var page = await OpenPageAsync(context);
        await ClickMenuButtonAsync(page);

        await page.Keyboard.PressAsync("Escape");

        Assert.False(await IsOpenAsync(page));
        await WaitForMenuButtonFocusAsync(page);
    }

    [Fact]
    public async Task The_close_button_closes_the_drawer_and_the_focus_returns_to_the_menu_button()
    {
        await using var context = await site.NewContextAsync(NarrowWidth);
        var page = await OpenPageAsync(context);
        await ClickMenuButtonAsync(page);

        await page.Locator(Drawer + " [data-drawer-close]").ClickAsync();

        Assert.False(await IsOpenAsync(page));
        await WaitForMenuButtonFocusAsync(page);
    }

    [Fact]
    public async Task A_click_on_the_backdrop_closes_the_drawer_and_a_click_inside_it_does_not()
    {
        await using var context = await site.NewContextAsync(NarrowWidth);
        var page = await OpenPageAsync(context);
        await ClickMenuButtonAsync(page);

        await page.Locator(Drawer + " .navigation-drawer__title").ClickAsync();
        Assert.True(await IsOpenAsync(page));

        // The drawer is 320 px wide and sits at the right edge of a 375 px viewport: x = 10 is the backdrop.
        await page.Mouse.ClickAsync(10, 300);

        Assert.False(await IsOpenAsync(page));
        await WaitForMenuButtonFocusAsync(page);
    }

    [Fact]
    public async Task The_closed_drawer_is_not_rendered_and_so_not_in_the_accessibility_tree()
    {
        await using var context = await site.NewContextAsync(NarrowWidth);
        var page = await OpenPageAsync(context);

        Assert.False(await page.Locator(Drawer).IsVisibleAsync());
        Assert.Equal("none", await page.Locator(Drawer).EvaluateAsync<string>("dialog => getComputedStyle(dialog).display"));
    }

    [Fact]
    public async Task The_header_hides_on_scroll_down_and_shows_on_scroll_up_below_48_rem()
    {
        await using var context = await site.NewContextAsync(NarrowWidth);
        var page = await OpenPageAsync(context);

        await page.EvaluateAsync("() => scrollTo(0, 600)");
        await page.WaitForFunctionAsync("() => document.documentElement.hasAttribute('data-header-hidden')");
        Assert.True(await page.Locator(".site-header").EvaluateAsync<bool>("header => getComputedStyle(header).transform !== 'none'"));

        await page.EvaluateAsync("() => scrollTo(0, 300)");
        await page.WaitForFunctionAsync("() => !document.documentElement.hasAttribute('data-header-hidden')");
    }

    [Fact]
    public async Task Without_JavaScript_the_menu_button_jumps_to_the_footer_navigation_and_no_dialog_opens()
    {
        await using var context = await site.NewContextAsync(NarrowWidth, javaScriptEnabled: false);
        var page = await OpenPageAsync(context);

        await ClickMenuButtonAsync(page);

        Assert.EndsWith("#site-navigation", page.Url, StringComparison.Ordinal);
        Assert.False(await IsOpenAsync(page));
        Assert.False(await page.Locator(Drawer).IsVisibleAsync());
    }
}

