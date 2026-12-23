using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Web.Components.ItemTint;
using VirtualEconomyIndex.Web.Components.Navigation;
using VirtualEconomyIndex.Web.Components.SiteHeader;
using VirtualEconomyIndex.Web.Features.Images;

namespace VirtualEconomyIndex.Web.Components.GamesMenu;

/// <summary>
/// The one menu of the header (design document section 4.6). Closed it names the game of the page in its colour; open it shows
/// every game as a picture, and the links that have no room in the bar. It opens without JavaScript; the menu script closes it
/// on Escape and on a click outside.
/// </summary>
public sealed class GamesMenuViewComponent(
    IStringLocalizer<GamesMenuViewComponent> localizer,
    IStringLocalizerFactory localizerFactory,
    IOptions<GamesMenuOptions> options,
    IItemImageUrlProvider imageUrlProvider) : ViewComponent
{
    private const int PictureWidthPixels = 256;

    /// <param name="games">The entries of <see cref="NavigationArea.HeaderGameMenu"/>.</param>
    /// <param name="currentGamePath">The path of the game of the page; null, or a path that is not in <paramref name="games"/>, for no game.</param>
    /// <param name="gameLinks">The pages of that game.</param>
    /// <param name="siteLinks">The pages that belong to no game.</param>
    /// <param name="signInLabel">The text of the sign-in link.</param>
    /// <param name="signInPath">The target of the sign-in link; null while accounts are switched off.</param>
    public IViewComponentResult Invoke(
        IReadOnlyList<NavigationEntry> games,
        string? currentGamePath,
        IReadOnlyList<SiteHeaderLink> gameLinks,
        IReadOnlyList<SiteHeaderLink> siteLinks,
        string signInLabel,
        string? signInPath)
    {
        ArgumentNullException.ThrowIfNull(games);

        var menuGames = games.Select(CreateGame).ToList();
        var model = new GamesMenuViewModel(
            localizer["Games"].Value,
            localizer["SiteLabel"].Value,
            menuGames.Find(game => game.Path == currentGamePath),
            gameLinks,
            siteLinks,
            menuGames,
            signInLabel,
            signInPath);

        // The explicit path: the Razor Pages view search does not look in Components/ by itself.
        return View("/Components/GamesMenu/Default.cshtml", model);
    }

    private GamesMenuGame CreateGame(NavigationEntry entry)
    {
        var picture = options.Value.Games.GetValueOrDefault(entry.Path.Trim('/'));
        var name = NavigationLabel.Resolve(entry, localizerFactory);
        return new GamesMenuGame(
            name,
            picture?.ShortName ?? name,
            entry.Path,
            picture is null ? null : imageUrlProvider.GetUrl(picture.ImageKey, PictureWidthPixels),
            ItemTintColour.AttributeValue(picture?.Tint));
    }
}
