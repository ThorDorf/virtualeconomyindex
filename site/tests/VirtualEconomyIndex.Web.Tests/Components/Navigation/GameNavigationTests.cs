using VirtualEconomyIndex.Web.Components.Navigation;

namespace VirtualEconomyIndex.Web.Tests.Components.Navigation;

public sealed class GameNavigationTests
{
    private static readonly NavigationEntry[] Games = [Entry("/cs2/"), Entry("/osrs/")];
    private static readonly NavigationEntry[] Pages = [Entry("/cs2/", "/cs2/"), Entry("/cs2/cases/", "/cs2/"), Entry("/osrs/", "/osrs/")];

    [Theory]
    [InlineData("osrs", "/osrs/")]
    [InlineData(null, null)]
    [InlineData("not-a-game", null)]
    public void The_start_page_is_that_of_a_released_game(string? currentGameSlug, string? hub) =>
        Assert.Equal(hub, GameNavigation.HubOf(Games, currentGameSlug));

    [Fact]
    public void A_game_gets_its_own_pages_and_no_game_gets_none()
    {
        Assert.Equal(["/cs2/", "/cs2/cases/"], GameNavigation.PagesOf(Pages, "/cs2/").Select(entry => entry.Path));
        Assert.Empty(GameNavigation.PagesOf(Pages, null));
    }

    private static NavigationEntry Entry(string path, string? parentPath = null) =>
        new(NavigationArea.Game, "Label", typeof(GameNavigationTests), path, 0, parentPath);
}
