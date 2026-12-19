using AngleSharp.Dom;
using VirtualEconomyIndex.Web.Pages.StyleGuide.Fixtures;
using VirtualEconomyIndex.Web.Tests.StyleGuide;

namespace VirtualEconomyIndex.Web.Tests.Components.NavigationDrawer;

/// <summary>Markup of every NavigationDrawer case in the style guide entry (convention C6 of the DES task file).</summary>
public sealed class NavigationDrawerMarkupTests : IDisposable
{
    private readonly StyleGuideApplicationFactory factory = new();

    public void Dispose() => factory.Dispose();

    [Theory]
    [InlineData("navigation-drawer--open")]
    [InlineData("navigation-drawer--open-current-entry")]
    public async Task Every_case_is_one_labelled_dialog_whose_first_focusable_element_is_the_close_button(string caseName)
    {
        var document = await StyleGuideDocument.LoadAsync(factory, "navigation-drawer");

        var stage = document.Case(caseName);

        var dialog = Assert.Single(stage.QuerySelectorAll("dialog"));
        Assert.Equal("navigation-drawer", dialog.ClassName);
        Assert.True(dialog.HasAttribute("data-style-guide-open"));
        var title = dialog.QuerySelector("h2.navigation-drawer__title");
        Assert.NotNull(title);
        Assert.Equal(title.Id, dialog.GetAttribute("aria-labelledby"));
        Assert.Equal("Menu", title.TextContent);
        var first = dialog.QuerySelector("button, a, summary, input, select");
        Assert.NotNull(first);
        Assert.True(first.HasAttribute("data-drawer-close"));
        Assert.Equal("Close menu", first.GetAttribute("aria-label"));
        Assert.NotNull(first.QuerySelector("svg"));
    }

    [Fact]
    public async Task The_regions_are_in_the_order_of_the_design_document()
    {
        var document = await StyleGuideDocument.LoadAsync(factory, "navigation-drawer");

        var body = document.Case("navigation-drawer--open").QuerySelector("dialog > div.navigation-drawer__body");

        Assert.NotNull(body);
        Assert.Equal(
            ["div.navigation-drawer__top", "div.navigation-drawer__games", "nav.navigation-drawer__navigation", "div.navigation-drawer__preferences", "div.navigation-drawer__account"],
            body.Children.Select(child => $"{child.LocalName}.{child.ClassName}"));
        Assert.NotNull(body.QuerySelector(".navigation-drawer__games .game-switcher"));
        Assert.NotNull(body.QuerySelector(".navigation-drawer__preferences .theme-switch"));
        var account = body.QuerySelector(".navigation-drawer__account")!;
        Assert.True(account.HasAttribute("data-account-region"));
        var signIn = account.QuerySelector("a[data-sign-in-link]");
        Assert.NotNull(signIn);
        Assert.Equal("/account/sign-in/", signIn.GetAttribute("href"));
        Assert.Equal("Sign in", signIn.TextContent.Trim());
    }

    [Fact]
    public async Task The_primary_navigation_lists_every_link_and_marks_no_entry_in_the_plain_open_case()
    {
        var document = await StyleGuideDocument.LoadAsync(factory, "navigation-drawer");

        var links = document.Case("navigation-drawer--open").QuerySelectorAll("nav.navigation-drawer__navigation ul > li > a.navigation-drawer__link");

        Assert.Equal(NavigationDrawerFixtures.LinksWithCurrent(null).Select(link => link.Path), links.Select(link => link.GetAttribute("href")));
        Assert.Equal(NavigationDrawerFixtures.LinksWithCurrent(null).Select(link => link.Text), links.Select(link => link.TextContent));
        Assert.All(links, link => Assert.Null(link.GetAttribute("aria-current")));
        Assert.Equal("Main menu", document.Case("navigation-drawer--open").QuerySelector("nav.navigation-drawer__navigation")!.GetAttribute("aria-label"));
    }

    [Fact]
    public async Task The_current_entry_case_marks_exactly_one_link()
    {
        var document = await StyleGuideDocument.LoadAsync(factory, "navigation-drawer");

        var current = document.Case("navigation-drawer--open-current-entry").QuerySelectorAll("a.navigation-drawer__link[aria-current]");

        var link = Assert.Single(current);
        Assert.Equal("page", link.GetAttribute("aria-current"));
        Assert.Equal(NavigationDrawerFixtures.CurrentPath, link.GetAttribute("href"));
    }

    [Fact]
    public async Task The_currency_selector_is_left_out_while_the_flag_is_off()
    {
        var document = await StyleGuideDocument.LoadAsync(factory, "navigation-drawer");

        Assert.Empty(document.Case("navigation-drawer--open").QuerySelectorAll(".currency-selector"));
    }

    [Fact]
    public async Task The_ids_of_the_sample_drawers_are_their_own_and_every_id_inside_a_drawer_is_unique()
    {
        var document = await StyleGuideDocument.LoadAsync(factory, "navigation-drawer");

        foreach (var caseName in new[] { "navigation-drawer--open", "navigation-drawer--open-current-entry" })
        {
            var identifiers = document.Case(caseName).QuerySelectorAll("[id]").Select(element => element.Id).ToList();
            Assert.Equal(identifiers.Count, identifiers.Distinct(StringComparer.Ordinal).Count());
            Assert.All(identifiers, identifier => Assert.StartsWith(NavigationDrawerFixtures.IdentifierPrefix + "-" + caseName["navigation-drawer--".Length..], identifier, StringComparison.Ordinal));
        }
    }

    [Fact]
    public async Task The_markup_holds_no_literal_style_or_script()
    {
        var document = await StyleGuideDocument.LoadAsync(factory, "navigation-drawer");

        var dialog = document.Case("navigation-drawer--open").QuerySelector("dialog")!;

        Assert.Empty(dialog.QuerySelectorAll("script"));
        Assert.Empty(dialog.QuerySelectorAll("[style]"));
        Assert.Empty(dialog.QuerySelectorAll("[class*='flex'], [class*='text-']"));
        Assert.All(dialog.QuerySelectorAll("[id]"), (IElement element) => Assert.False(string.IsNullOrWhiteSpace(element.Id)));
    }
}
