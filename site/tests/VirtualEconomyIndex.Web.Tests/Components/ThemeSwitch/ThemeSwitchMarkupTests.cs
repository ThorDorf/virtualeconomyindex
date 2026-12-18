using VirtualEconomyIndex.Web.Tests.StyleGuide;

namespace VirtualEconomyIndex.Web.Tests.Components.ThemeSwitch;

public sealed class ThemeSwitchMarkupTests : IDisposable
{
    private readonly StyleGuideApplicationFactory factory = new();

    public void Dispose() => factory.Dispose();

    [Theory]
    [InlineData("theme-switch--closed", false)]
    [InlineData("theme-switch--open-dark", true)]
    [InlineData("theme-switch--open-light", true)]
    [InlineData("theme-switch--open-system", true)]
    [InlineData("theme-switch--palette-on", true)]
    public async Task Every_case_follows_the_menu_contract_inside_the_theme_switch_block(string caseName, bool isOpen)
    {
        var document = await StyleGuideDocument.LoadAsync(factory, "theme-switch");

        var block = document.Case(caseName).QuerySelector("div.theme-switch");

        Assert.NotNull(block);
        Assert.Equal("theme-switch", block.GetAttribute("data-enhance"));
        Assert.False(block.HasAttribute("data-ready"));
        var menu = block.QuerySelector(":scope > details.menu");
        Assert.NotNull(menu);
        Assert.Equal("menu", menu.GetAttribute("data-enhance"));
        Assert.Equal(isOpen, menu.HasAttribute("open"));
        Assert.NotNull(menu.QuerySelector(":scope > summary.menu__trigger"));
        Assert.NotNull(menu.QuerySelector(":scope > div.menu__panel > ul.menu__list"));
        Assert.All(menu.QuerySelectorAll(".menu__item"), item => Assert.Equal("button", item.LocalName));
    }

    [Fact]
    public async Task The_trigger_is_an_icon_button_with_a_label_and_both_icons()
    {
        var document = await StyleGuideDocument.LoadAsync(factory, "theme-switch");

        var trigger = document.Case("theme-switch--closed").QuerySelector("summary.menu__trigger")!;

        Assert.Equal("Theme", trigger.GetAttribute("aria-label"));
        Assert.Equal("/images/icons.svg#moon", trigger.QuerySelector(".theme-switch__icon--moon use")!.GetAttribute("href"));
        Assert.Equal("/images/icons.svg#sun", trigger.QuerySelector(".theme-switch__icon--sun use")!.GetAttribute("href"));
    }

    [Fact]
    public async Task There_are_three_theme_choices_with_icons_and_none_is_pressed_before_the_script_runs()
    {
        var document = await StyleGuideDocument.LoadAsync(factory, "theme-switch");

        var choices = document.Case("theme-switch--open-dark").QuerySelectorAll("button.menu__item[data-theme-choice]");

        Assert.Equal(["dark", "light", "system"], choices.Select(choice => choice.GetAttribute("data-theme-choice")));
        Assert.Equal(["moon", "sun", "monitor"], choices.Select(choice => choice.QuerySelector("use")!.GetAttribute("href")!.Split('#')[1]));
        Assert.Equal(["Dark", "Light", "Match system"], choices.Select(choice => choice.TextContent.Trim()));
        Assert.All(choices, choice => Assert.Equal("button", choice.GetAttribute("type")));
        Assert.All(choices, choice => Assert.Equal("false", choice.GetAttribute("aria-pressed")));
    }

    [Fact]
    public async Task The_change_palette_toggle_is_a_toggle_with_its_enhance_key()
    {
        var document = await StyleGuideDocument.LoadAsync(factory, "theme-switch");

        var toggle = document.Case("theme-switch--palette-on").QuerySelector(".menu__list label.toggle")!;

        var input = toggle.QuerySelector("input.toggle__input")!;
        Assert.Equal("switch", input.GetAttribute("role"));
        Assert.Equal("change-palette", input.GetAttribute("name"));
        Assert.Equal("change-palette", input.GetAttribute("data-enhance"));
        Assert.Equal("Blue and orange for change", toggle.QuerySelector(".toggle__label")!.TextContent.Trim());
    }

    [Fact]
    public async Task The_theme_switch_block_and_its_menu_write_no_id_attribute()
    {
        var document = await StyleGuideDocument.LoadAsync(factory, "theme-switch");

        foreach (var themeCase in new[] { "closed", "open-dark", "palette-on" })
        {
            var block = document.Case("theme-switch--" + themeCase).QuerySelector("div.theme-switch")!;
            Assert.DoesNotContain(block.QuerySelectorAll("[id]"), element => !element.ClassList.Contains("toggle__input"));
        }
    }

    [Fact]
    public async Task Only_the_palette_case_is_marked_for_the_change_palette()
    {
        var document = await StyleGuideDocument.LoadAsync(factory, "theme-switch");

        Assert.Single(document.Document.QuerySelectorAll("[data-style-guide-palette='change']"));
        Assert.NotNull(document.Case("theme-switch--palette-on"));
        Assert.Equal("change", document.Case("theme-switch--palette-on").GetAttribute("data-style-guide-palette"));
    }

    [Fact]
    public async Task The_page_requires_the_menu_and_theme_switch_scripts()
    {
        var document = await StyleGuideDocument.LoadAsync(factory, "theme-switch");

        var sources = document.Document.QuerySelectorAll("script[type='module']").Select(script => script.GetAttribute("src")!).ToList();
        Assert.Contains(sources, source => source.StartsWith("/scripts/menu.js", StringComparison.Ordinal));
        Assert.Contains(sources, source => source.StartsWith("/scripts/theme-switch.js", StringComparison.Ordinal));
    }

    [Theory]
    [InlineData("light")]
    [InlineData("system")]
    [InlineData("dark")]
    public async Task The_server_reads_and_writes_no_theme_cookie(string themeCookie)
    {
        using var plainClient = factory.CreateClient();
        using var plainResponse = await plainClient.GetAsync(new Uri("/style-guide/theme-switch/", UriKind.Relative));
        var plainHtml = await plainResponse.Content.ReadAsStringAsync();

        using var cookieClient = factory.CreateClient();
        using var request = new HttpRequestMessage(HttpMethod.Get, new Uri("/style-guide/theme-switch/", UriKind.Relative));
        request.Headers.Add("Cookie", $"theme={themeCookie}; change-palette=blue-orange");
        using var cookieResponse = await cookieClient.SendAsync(request);
        var cookieHtml = await cookieResponse.Content.ReadAsStringAsync();

        Assert.Equal(plainHtml, cookieHtml);
        Assert.False(plainResponse.Headers.Contains("Set-Cookie"));
        Assert.False(cookieResponse.Headers.Contains("Set-Cookie"));
    }
}
