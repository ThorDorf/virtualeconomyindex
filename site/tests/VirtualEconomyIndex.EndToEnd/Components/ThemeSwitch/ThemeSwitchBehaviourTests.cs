using Microsoft.Playwright;
using VirtualEconomyIndex.EndToEnd.Visual;

namespace VirtualEconomyIndex.EndToEnd.Components.ThemeSwitch;

[Collection(StyleGuideSiteCollection.Name)]
[Trait("Category", "EndToEnd")]
public sealed class ThemeSwitchBehaviourTests(StyleGuideSiteFixture site)
{
    private const string Path = "/style-guide/theme-switch/";
    private const string Block = "[data-style-guide-case='theme-switch--closed'] .theme-switch";
    private const string Trigger = Block + " summary";

    private static async Task<IPage> OpenPageAsync(IBrowserContext context)
    {
        var page = await context.NewPageAsync();
        await page.GotoAsync(Path);
        return page;
    }

    private static Task<string?> RootAttributeAsync(IPage page, string name) =>
        page.EvaluateAsync<string?>("name => document.documentElement.getAttribute(name)", name);

    private static async Task<string?> CookieValueAsync(IBrowserContext context, string name) =>
        (await context.CookiesAsync()).FirstOrDefault(cookie => cookie.Name == name)?.Value;

    [Fact]
    public async Task Choosing_light_sets_the_attribute_and_the_cookie_without_a_reload_and_survives_a_reload()
    {
        await using var context = await site.NewContextAsync(bypassContentSecurityPolicy: true);
        var page = await OpenPageAsync(context);
        await page.EvaluateAsync("() => { window.themeSwitchMarker = 'kept'; }");

        await page.Locator(Trigger).ClickAsync();
        await page.Locator(Block + " [data-theme-choice='light']").ClickAsync();

        Assert.Equal("light", await RootAttributeAsync(page, "data-theme"));
        Assert.Equal("light", await CookieValueAsync(context, "theme"));
        Assert.Equal("kept", await page.EvaluateAsync<string>("() => window.themeSwitchMarker"));

        await page.ReloadAsync();

        Assert.Equal("light", await RootAttributeAsync(page, "data-theme"));
        Assert.Equal("true", await page.Locator(Block + " [data-theme-choice='light']").GetAttributeAsync("aria-pressed"));
    }

    [Theory]
    [InlineData(null, "system")]
    [InlineData("dark", "dark")]
    [InlineData("light", "light")]
    [InlineData("system", "system")]
    public async Task Exactly_one_choice_is_pressed_after_load_and_it_is_the_active_theme(string? themeCookie, string expected)
    {
        var cookies = themeCookie is null ? null : new Dictionary<string, string> { [StyleGuideSiteFixture.ThemeCookieName] = themeCookie };
        await using var context = await site.NewContextAsync(cookies: cookies, bypassContentSecurityPolicy: true);
        var page = await OpenPageAsync(context);

        var pressed = page.Locator(Block + " [data-theme-choice][aria-pressed='true']");

        Assert.Equal(1, await pressed.CountAsync());
        Assert.Equal(expected, await pressed.GetAttributeAsync("data-theme-choice"));
    }

    [Fact]
    public async Task The_palette_toggle_sets_and_removes_the_attribute_and_the_cookie_and_survives_a_reload()
    {
        await using var context = await site.NewContextAsync(bypassContentSecurityPolicy: true);
        var page = await OpenPageAsync(context);
        var toggle = page.Locator(Block + " [data-enhance='change-palette']");

        await page.Locator(Trigger).ClickAsync();
        await toggle.CheckAsync(new LocatorCheckOptions { Force = true });

        Assert.Equal("blue-orange", await RootAttributeAsync(page, "data-change-palette"));
        Assert.Equal("blue-orange", await CookieValueAsync(context, "change-palette"));

        await page.ReloadAsync();

        Assert.Equal("blue-orange", await RootAttributeAsync(page, "data-change-palette"));
        Assert.True(await toggle.IsCheckedAsync());

        await page.Locator(Trigger).ClickAsync();
        await toggle.UncheckAsync(new LocatorUncheckOptions { Force = true });

        Assert.Null(await RootAttributeAsync(page, "data-change-palette"));
        Assert.Null(await CookieValueAsync(context, "change-palette"));
    }

    [Fact]
    public async Task The_control_is_visible_once_the_script_has_run()
    {
        await using var context = await site.NewContextAsync(bypassContentSecurityPolicy: true);
        var page = await OpenPageAsync(context);

        Assert.True(await page.Locator(Block).IsVisibleAsync());
        Assert.NotNull(await page.Locator(Block).GetAttributeAsync("data-ready"));
    }

    [Fact]
    public async Task Without_JavaScript_the_control_is_not_visible_and_the_page_follows_the_device()
    {
        await using var context = await site.NewContextAsync(javaScriptEnabled: false, bypassContentSecurityPolicy: true);
        var page = await OpenPageAsync(context);

        Assert.False(await page.Locator(Block).IsVisibleAsync());
        Assert.Equal("system", await RootAttributeAsync(page, "data-theme"));
    }
}
