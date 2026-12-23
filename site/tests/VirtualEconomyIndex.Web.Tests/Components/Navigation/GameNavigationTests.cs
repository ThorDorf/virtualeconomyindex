using VirtualEconomyIndex.Web.Components.Navigation;

namespace VirtualEconomyIndex.Web.Tests.Components.Navigation;

public sealed class GameNavigationTests
{
    private static readonly NavigationEntry[] Games = [Entry("/cs2/"), Entry("/osrs/")];
    private static readonly NavigationEntry[] Entries = [Entry("/cs2/"), Entry("/cs2/cases/"), Entry("/indexes/"), Entry("/learn/", "/cs2/")];

    [Fact]
    public void On_a_page_of_another_game_its_hub_replaces_the_hub_and_foreign_lists_are_left_out() =>
        Assert.Equal(["/osrs/", "/indexes/"], GameNavigation.ForGame(Entries, Games, "osrs").Select(entry => entry.Path));

    [Theory]
    [InlineData("cs2")]
    [InlineData(null)]
    [InlineData("not-a-game")]
    public void On_the_pages_of_the_game_itself_and_of_no_game_everything_stays(string? currentGameSlug) =>
        Assert.Equal(Entries, GameNavigation.ForGame(Entries, Games, currentGameSlug));

    [Fact]
    public void A_link_every_game_has_shows_in_the_menus_of_its_own_game_only()
    {
        NavigationEntry[] entries = [Entry("/cs2/tools/"), Entry("/osrs/tools/") with { IsOnlyInItsGame = true }];

        Assert.Equal(["/cs2/tools/"], GameNavigation.ForGame(entries, Games, null).Select(entry => entry.Path));
        Assert.Equal(["/osrs/tools/"], GameNavigation.ForGame(entries, Games, "osrs").Select(entry => entry.Path));
    }

    private static NavigationEntry Entry(string path, string? parentPath = null) =>
        new(NavigationArea.Header, "Label", typeof(GameNavigationTests), path, 0, parentPath);
}
