using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Localization;

namespace VirtualEconomyIndex.Web.Components.GamesMenu;

/// <summary>
/// The menu of games in the header (design document section 4.6): closed it names the game of the page and shows that there are
/// others, open it shows every game as an icon. It opens without JavaScript; the menu script closes it on Escape and on a click
/// outside.
/// </summary>
public sealed class GamesMenuViewComponent(IStringLocalizer<GamesMenuViewComponent> localizer) : ViewComponent
{
    private const int PeekingCount = 4;

    /// <param name="games">The released games.</param>
    /// <param name="currentGame">The game of the page, or null.</param>
    public IViewComponentResult Invoke(IReadOnlyList<GamesMenuGame> games, GamesMenuGame? currentGame)
    {
        ArgumentNullException.ThrowIfNull(games);

        var others = games.Where(game => game != currentGame).ToList();
        return View(
            "/Components/GamesMenu/Default.cshtml", // The explicit path: the Razor Pages view search does not look in Components/ by itself.
            new GamesMenuViewModel(
                localizer["Games"].Value,
                games,
                currentGame,
                [.. others.Where(game => game.ImageKey is not null).Take(PeekingCount)],
                localizer["Choose"].Value,
                localizer["More", others.Count].Value,
                localizer["AllGames"].Value,
                "/"));
    }
}
