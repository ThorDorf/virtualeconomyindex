using VirtualEconomyIndex.Web.Tests.StyleGuide;

namespace VirtualEconomyIndex.Web.Tests.Components.Menu;

public sealed class MenuMarkupTests : IDisposable
{
    private readonly StyleGuideApplicationFactory factory = new();

    public void Dispose() => factory.Dispose();

    [Theory]
    [InlineData("menu--closed")]
    [InlineData("menu--open")]
    [InlineData("menu--open-current-item")]
    [InlineData("menu--align-end")]
    [InlineData("menu--focus")]
    public async Task Every_case_follows_the_menu_markup_contract(string caseName)
    {
        var document = await StyleGuideDocument.LoadAsync(factory, "menu");

        var menu = document.Case(caseName).QuerySelector("details.menu");

        Assert.NotNull(menu);
        Assert.Equal("menu", menu.GetAttribute("data-enhance"));
        Assert.NotNull(menu.QuerySelector(":scope > summary.menu__trigger"));
        Assert.NotNull(menu.QuerySelector(":scope > div.menu__panel > ul.menu__list > li > .menu__item"));
        Assert.All(menu.QuerySelectorAll(".menu__item"), item => Assert.True(item.LocalName is "a" or "button"));
        Assert.All(menu.QuerySelectorAll("button.menu__item"), item => Assert.Equal("button", item.GetAttribute("type")));
        Assert.Null(menu.GetAttribute("id"));
    }

    [Fact]
    public async Task The_closed_case_has_no_open_attribute_and_the_open_cases_have_it()
    {
        var document = await StyleGuideDocument.LoadAsync(factory, "menu");

        Assert.False(document.Case("menu--closed").QuerySelector("details")!.HasAttribute("open"));
        Assert.True(document.Case("menu--open").QuerySelector("details")!.HasAttribute("open"));
    }

    [Fact]
    public async Task The_current_and_pressed_items_carry_their_attributes()
    {
        var document = await StyleGuideDocument.LoadAsync(factory, "menu");

        var stage = document.Case("menu--open-current-item");

        Assert.NotNull(stage.QuerySelector("a.menu__item[aria-current='page']"));
        Assert.NotNull(stage.QuerySelector("button.menu__item[aria-pressed='true']"));
    }

    [Fact]
    public async Task The_align_end_case_uses_the_modifier_and_the_focus_case_forces_focus()
    {
        var document = await StyleGuideDocument.LoadAsync(factory, "menu");

        Assert.NotNull(document.Case("menu--align-end").QuerySelector("details.menu.menu--align-end"));
        Assert.Equal("focus", document.Case("menu--focus").GetAttribute("data-force-state"));
    }

    [Fact]
    public async Task The_page_requires_the_menu_script()
    {
        var document = await StyleGuideDocument.LoadAsync(factory, "menu");

        Assert.Contains(document.Document.QuerySelectorAll("script[type='module']"), script => script.GetAttribute("src")!.StartsWith("/scripts/menu.js", StringComparison.Ordinal));
    }
}
