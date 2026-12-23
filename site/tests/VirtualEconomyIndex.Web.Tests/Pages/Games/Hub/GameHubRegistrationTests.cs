using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Data.Queries.Catalogue;
using VirtualEconomyIndex.Web.Components.Navigation;
using VirtualEconomyIndex.Web.Pages.Games.Hub;

namespace VirtualEconomyIndex.Web.Tests.Pages.Games.Hub;

/// <summary>The navigation and sitemap entries of the game hub.</summary>
public sealed class GameHubRegistrationTests
{
    [Fact]
    public async Task The_header_game_gives_items_a_game_menu_entry_and_a_footer_entry_per_filled_top_category()
    {
        var entries = await Provider(new FixedGameListQuery(HubSamples.Game), HubSamples.GameSlug).GetEntriesAsync(CancellationToken.None);

        Assert.Equal(
            [
                (NavigationArea.HeaderGameMenu, "Sample Game", "/sample-game/"),
                (NavigationArea.Header, "Items", "/sample-game/"),
                (NavigationArea.Footer, "Rifles", "/sample-game/rifles/"),
                (NavigationArea.Footer, "Knives", "/sample-game/knives/"),
            ],
            entries.Select(entry => (entry.Area, entry.LabelResourceKey, entry.Path)).ToList());
    }

    [Fact]
    public async Task A_category_whose_list_is_hidden_has_no_footer_entry()
    {
        var entries = await Provider(new FixedGameListQuery(HubSamples.Game), HubSamples.GameSlug, "/sample-game/knives/").GetEntriesAsync(CancellationToken.None);

        Assert.Equal("Rifles", Assert.Single(entries, entry => entry.Area == NavigationArea.Footer).LabelResourceKey);
    }

    [Fact]
    public async Task A_game_that_is_not_the_header_game_gives_only_its_menu_entry()
    {
        var entries = await Provider(new FixedGameListQuery(HubSamples.Game), "another-game").GetEntriesAsync(CancellationToken.None);

        Assert.Equal(NavigationArea.HeaderGameMenu, Assert.Single(entries).Area);
    }

    [Fact]
    public async Task When_the_database_cannot_be_read_there_are_no_entries()
    {
        var entries = await Provider(new FailingGameListQuery(), HubSamples.GameSlug).GetEntriesAsync(CancellationToken.None);

        Assert.Empty(entries);
    }

    private static GameHubNavigationEntryProvider Provider(IGameListQuery games, string headerGameSlug, params string[] hiddenPaths) => new(
        games,
        new FakeGameHubQuery(HubSamples.Hub()),
        new FixedIndexStates(hiddenPaths),
        Options.Create(new GameHubOptions { HeaderGameSlug = headerGameSlug }),
        NullLogger<GameHubNavigationEntryProvider>.Instance);
}
