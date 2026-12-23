using Microsoft.Playwright;
using VirtualEconomyIndex.EndToEnd.Visual;

namespace VirtualEconomyIndex.EndToEnd.Components.GamesMenu;

/// <summary>The menu of the header, which holds every link that has no room in the bar.</summary>
[Collection(StyleGuideSiteCollection.Name)]
[Trait("Category", "EndToEnd")]
public sealed class GamesMenuBehaviourTests(StyleGuideSiteFixture site)
{
    private const string Path = "/style-guide/menu/";
    private const string Menu = ".site-header .games-menu";
    private const string Trigger = Menu + " > summary";
    private const string Panel = Menu + " .games-menu__panel";
    private const int NarrowWidth = 375;

    private static async Task<IPage> OpenPageAsync(IBrowserContext context)
    {
        var page = await context.NewPageAsync();
        await page.GotoAsync(Path);
        return page;
    }

    private static Task<bool> IsOpenAsync(IPage page) => page.Locator(Menu).EvaluateAsync<bool>("menu => menu.open");

    [Theory]
    [InlineData(NarrowWidth, true)]
    [InlineData(NarrowWidth, false)]
    [InlineData(1280, true)]
    [InlineData(1280, false)]
    public async Task The_menu_opens_below_the_bar_with_and_without_JavaScript(int width, bool javaScriptEnabled)
    {
        await using var context = await site.NewContextAsync(width, javaScriptEnabled: javaScriptEnabled);
        var page = await OpenPageAsync(context);
        Assert.False(await page.Locator(Panel).IsVisibleAsync());

        await page.Locator(Trigger).ClickAsync();

        Assert.True(await page.Locator(Panel).IsVisibleAsync());
        var header = await page.Locator(".site-header").First.BoundingBoxAsync();
        var panel = await page.Locator(Panel).First.BoundingBoxAsync();
        Assert.InRange(panel!.Y, header!.Y + header.Height - 2, header.Y + header.Height + 2);
        Assert.InRange(panel.Width, header.Width - 1, header.Width + 1);
    }

    [Fact]
    public async Task The_keyboard_opens_the_menu_and_escape_closes_it_with_the_focus_on_the_trigger()
    {
        await using var context = await site.NewContextAsync();
        var page = await OpenPageAsync(context);
        await page.Locator(Trigger).FocusAsync();

        await page.Keyboard.PressAsync("Enter");
        Assert.True(await IsOpenAsync(page));
        await page.Keyboard.PressAsync("Tab");
        await page.Keyboard.PressAsync("Escape");

        Assert.False(await IsOpenAsync(page));
        Assert.True(await page.Locator(Trigger).EvaluateAsync<bool>("trigger => trigger === document.activeElement"));
    }

    [Fact]
    public async Task The_header_hides_on_scroll_down_and_shows_on_scroll_up_below_48_rem()
    {
        await using var context = await site.NewContextAsync(NarrowWidth);
        var page = await OpenPageAsync(context);

        await page.EvaluateAsync("() => scrollTo(0, 600)");
        await page.WaitForFunctionAsync("() => document.documentElement.hasAttribute('data-header-hidden')");
        Assert.True(await page.Locator(".site-header").First.EvaluateAsync<bool>("header => getComputedStyle(header).transform !== 'none'"));

        await page.EvaluateAsync("() => scrollTo(0, 300)");
        await page.WaitForFunctionAsync("() => !document.documentElement.hasAttribute('data-header-hidden')");
    }
}
