using Microsoft.Extensions.Logging.Abstractions;
using VirtualEconomyIndex.Data.Queries.Catalogue;
using VirtualEconomyIndex.Web.Components.Navigation;
using VirtualEconomyIndex.Web.Pages.AllItems.List;
using VirtualEconomyIndex.Web.Pages.Games.Hub;
using VirtualEconomyIndex.Web.Tests.Pages.AllItems.List;
using VirtualEconomyIndex.Web.Tests.Pages.Methodology.Pages;

namespace VirtualEconomyIndex.Web.Tests.Pages.Games.Hub;

/// <summary>The navigation entries every game has.</summary>
public sealed class GameHubRegistrationTests
{
    [Fact]
    public async Task Every_released_game_has_its_place_in_the_menu_and_its_own_first_pages()
    {
        var entries = await Provider(new FixedGameListQuery(HubSamples.Game), itemPageCount: 3).GetEntriesAsync(CancellationToken.None);

        Assert.Equal(
            [
                (NavigationArea.HeaderGameMenu, "Sample Game", "/sample-game/", null),
                (NavigationArea.Game, "Overview", "/sample-game/", "/sample-game/"),
                (NavigationArea.Game, "BreadcrumbAllItems", "/sample-game/all-items/", "/sample-game/"),
            ],
            entries.Select(entry => (entry.Area, entry.LabelResourceKey, entry.Path, entry.ParentPath)).ToList());
    }

    [Fact]
    public async Task The_list_of_all_items_is_not_linked_while_it_is_empty()
    {
        var entries = await Provider(new FixedGameListQuery(HubSamples.Game), itemPageCount: 0).GetEntriesAsync(CancellationToken.None);

        Assert.DoesNotContain(entries, entry => entry.Path == "/sample-game/all-items/");
    }

    [Fact]
    public async Task When_the_database_cannot_be_read_there_are_no_entries()
    {
        var entries = await Provider(new FailingGameListQuery(), itemPageCount: 3).GetEntriesAsync(CancellationToken.None);

        Assert.Empty(entries);
    }

    private static GameHubNavigationEntryProvider Provider(IGameListQuery games, int itemPageCount) => new(
        games,
        new FixedAllItemsPageQuery(itemPageCount),
        MethodologyTestSupport.Localizer<AllItemsModel>(),
        NullLogger<GameHubNavigationEntryProvider>.Instance);
}
