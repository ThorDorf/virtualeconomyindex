using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Localization;

namespace VirtualEconomyIndex.Web.Components.GamesMenu;

/// <summary>
/// The menu "Games" of the header (design document section 4.6), the same on every page: every game as a picture. It opens without
/// JavaScript; the menu script closes it on Escape and on a click outside.
/// </summary>
public sealed class GamesMenuViewComponent(IStringLocalizer<GamesMenuViewComponent> localizer) : ViewComponent
{
    /// <param name="games">The released games.</param>
    /// <param name="currentGame">The game of the page, or null.</param>
    /// <param name="signInLabel">The text of the sign-in link.</param>
    /// <param name="signInPath">The target of the sign-in link; null while accounts are switched off.</param>
    public IViewComponentResult Invoke(IReadOnlyList<GamesMenuGame> games, GamesMenuGame? currentGame, string signInLabel, string? signInPath)
    {
        ArgumentNullException.ThrowIfNull(games);

        // The explicit path: the Razor Pages view search does not look in Components/ by itself.
        return View("/Components/GamesMenu/Default.cshtml", new GamesMenuViewModel(localizer["Games"].Value, games, currentGame, signInLabel, signInPath));
    }
}
