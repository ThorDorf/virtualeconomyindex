using VirtualEconomyIndex.Web.Pages.StyleGuide.Fixtures;
using VirtualEconomyIndex.Web.Tests.StyleGuide;

namespace VirtualEconomyIndex.Web.Tests.Components.GameSwitcher;

/// <summary>Markup of every GameSwitcher case in the style guide entry (convention C6 of the DES task file).</summary>
public sealed class GameSwitcherMarkupTests : IDisposable
{
    private readonly StyleGuideApplicationFactory factory = new();

    public void Dispose() => factory.Dispose();

    [Theory]
    [InlineData("game-switcher--all-games")]
    [InlineData("game-switcher--current-game")]
    [InlineData("game-switcher--open")]
    [InlineData("game-switcher--long-game-name")]
    [InlineData("game-switcher--hover")]
    [InlineData("game-switcher--focus")]
    public async Task Every_case_follows_the_menu_contract_inside_the_game_switcher_block(string caseName)
    {
        var document = await StyleGuideDocument.LoadAsync(factory, "game-switcher");

        var block = document.Case(caseName).QuerySelector("div.game-switcher");

        Assert.NotNull(block);
        var menu = block.QuerySelector(":scope > details.menu[data-enhance='menu']");
        Assert.NotNull(menu);
        Assert.NotNull(menu.QuerySelector(":scope > summary.menu__trigger"));
        Assert.NotNull(menu.QuerySelector(":scope > div.menu__panel > ul.menu__list > li > a.menu__item"));
        Assert.Null(block.GetAttribute("id"));
        Assert.Null(menu.GetAttribute("id"));
    }

    [Fact]
    public async Task Every_item_is_a_plain_link_to_the_root_or_to_a_game_hub()
    {
        var document = await StyleGuideDocument.LoadAsync(factory, "game-switcher");

        var links = document.Case("game-switcher--all-games").QuerySelectorAll("a.menu__item");

        Assert.Equal(GameSwitcherFixtures.Games.Count + 1, links.Length);
        Assert.Equal("/", links[0].GetAttribute("href"));
        Assert.Equal(GameSwitcherFixtures.Games.Select(game => $"/{game.Slug}/"), links.Skip(1).Select(link => link.GetAttribute("href")));
        Assert.All(links, link => Assert.Null(link.GetAttribute("data-enhance")));
        Assert.Empty(document.Case("game-switcher--all-games").QuerySelectorAll("button"));
    }

    [Fact]
    public async Task Without_a_current_game_the_summary_reads_all_games_and_the_root_link_is_current()
    {
        var document = await StyleGuideDocument.LoadAsync(factory, "game-switcher");

        var stage = document.Case("game-switcher--all-games");

        Assert.Equal("All games", stage.QuerySelector("span.game-switcher__label")?.TextContent);
        var current = stage.QuerySelectorAll("a.menu__item[aria-current='page']");
        Assert.Single(current);
        Assert.Equal("/", current[0].GetAttribute("href"));
    }

    [Fact]
    public async Task With_the_cs2_game_the_summary_reads_its_name_and_exactly_one_item_is_current()
    {
        var document = await StyleGuideDocument.LoadAsync(factory, "game-switcher");

        var stage = document.Case("game-switcher--current-game");

        Assert.Equal("Counter-Strike 2", stage.QuerySelector("span.game-switcher__label")?.TextContent);
        var current = stage.QuerySelectorAll("a.menu__item[aria-current='page']");
        Assert.Single(current);
        Assert.Equal("/cs2/", current[0].GetAttribute("href"));
    }

    [Fact]
    public async Task The_open_case_is_an_open_menu_and_the_other_cases_are_closed()
    {
        var document = await StyleGuideDocument.LoadAsync(factory, "game-switcher");

        Assert.True(document.Case("game-switcher--open").QuerySelector("details")!.HasAttribute("open"));
        Assert.False(document.Case("game-switcher--all-games").QuerySelector("details")!.HasAttribute("open"));
        Assert.False(document.Case("game-switcher--current-game").QuerySelector("details")!.HasAttribute("open"));
    }

    [Fact]
    public async Task The_longest_game_name_is_printed_in_full_in_the_label_for_the_css_to_truncate()
    {
        var document = await StyleGuideDocument.LoadAsync(factory, "game-switcher");

        var label = document.Case("game-switcher--long-game-name").QuerySelector("span.game-switcher__label");

        Assert.Equal("Old School RuneScape and RuneScape 3 Grand Exchange Items", label?.TextContent);
    }

    [Fact]
    public async Task The_page_requires_the_menu_script()
    {
        var document = await StyleGuideDocument.LoadAsync(factory, "game-switcher");

        Assert.Contains(document.Document.QuerySelectorAll("script[type='module']"), script => script.GetAttribute("src")!.StartsWith("/scripts/menu.js", StringComparison.Ordinal));
    }
}
