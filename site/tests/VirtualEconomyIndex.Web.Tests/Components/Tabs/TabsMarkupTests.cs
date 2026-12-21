using VirtualEconomyIndex.Web.Tests.StyleGuide;

namespace VirtualEconomyIndex.Web.Tests.Components.Tabs;

/// <summary>Markup of the tabs style guide cases (convention C6 of the DES task file).</summary>
public sealed class TabsMarkupTests
{
    [Theory]
    [InlineData("tabs--three-items", 3)]
    [InlineData("tabs--seven-items-mobile-overflow", 7)]
    [InlineData("tabs--second-current", 3)]
    [InlineData("tabs--hover", 3)]
    [InlineData("tabs--focus", 3)]
    public async Task Every_tab_is_a_link_in_one_navigation_element(string caseName, int expectedTabs)
    {
        using var factory = new StyleGuideApplicationFactory();
        var document = await StyleGuideDocument.LoadAsync(factory, "tabs");

        var navigation = document.Case(caseName).QuerySelector("nav.tabs");

        Assert.NotNull(navigation);
        Assert.Equal("Item categories", navigation.GetAttribute("aria-label"));
        var tabs = navigation.QuerySelectorAll("a.tabs__item[href]");
        Assert.Equal(expectedTabs, tabs.Length);
        Assert.Equal(expectedTabs, navigation.Children.Length);
    }

    [Theory]
    [InlineData("tabs--three-items")]
    [InlineData("tabs--seven-items-mobile-overflow")]
    [InlineData("tabs--second-current")]
    [InlineData("tabs--hover")]
    [InlineData("tabs--focus")]
    public async Task Exactly_one_tab_is_the_current_page(string caseName)
    {
        using var factory = new StyleGuideApplicationFactory();
        var document = await StyleGuideDocument.LoadAsync(factory, "tabs");

        var current = document.Case(caseName).QuerySelectorAll("[aria-current]");

        var only = Assert.Single(current);
        Assert.Equal("page", only.GetAttribute("aria-current"));
        Assert.Equal("A", only.TagName);
        Assert.Contains("tabs__item", only.ClassList);
    }

    [Fact]
    public async Task The_second_tab_is_current_in_the_second_current_case()
    {
        using var factory = new StyleGuideApplicationFactory();
        var document = await StyleGuideDocument.LoadAsync(factory, "tabs");

        var tabs = document.Case("tabs--second-current").QuerySelectorAll("a.tabs__item");

        Assert.Null(tabs[0].GetAttribute("aria-current"));
        Assert.Equal("page", tabs[1].GetAttribute("aria-current"));
        Assert.Null(tabs[2].GetAttribute("aria-current"));
    }

    [Fact]
    public async Task The_component_uses_no_tablist_roles_and_no_script()
    {
        using var factory = new StyleGuideApplicationFactory();
        var document = await StyleGuideDocument.LoadAsync(factory, "tabs");

        var caseElement = document.Case("tabs--three-items");

        Assert.Empty(caseElement.QuerySelectorAll("[role]"));
        Assert.Empty(caseElement.QuerySelectorAll("script"));
    }

    [Fact]
    public async Task The_forced_hover_and_focus_cases_mark_their_stage()
    {
        using var factory = new StyleGuideApplicationFactory();
        var document = await StyleGuideDocument.LoadAsync(factory, "tabs");

        Assert.Equal("hover", document.Case("tabs--hover").GetAttribute("data-force-state"));
        Assert.Equal("focus", document.Case("tabs--focus").GetAttribute("data-force-state"));
    }
}
