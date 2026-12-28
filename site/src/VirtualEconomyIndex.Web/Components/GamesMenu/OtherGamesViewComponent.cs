using Microsoft.AspNetCore.Mvc;
using VirtualEconomyIndex.Web.Components.Layout;
using VirtualEconomyIndex.Web.Components.Navigation;

namespace VirtualEconomyIndex.Web.Components.GamesMenu;

/// <summary>The way on at the foot of the page of a game: every other game as an icon.</summary>
public sealed class OtherGamesViewComponent(INavigationService navigationService, GameFaces gameFaces, Microsoft.Extensions.Localization.IStringLocalizerFactory localizerFactory) : ViewComponent
{
    public async Task<IViewComponentResult> InvokeAsync()
    {
        var cancellationToken = HttpContext.RequestAborted;
        var entries = await navigationService.GetEntriesAsync(NavigationArea.HeaderGameMenu, cancellationToken);
        var hub = GameNavigation.HubOf(entries, ViewData[LayoutViewDataKeys.CurrentGameSlug] as string);
        var faces = await gameFaces.GetAsync(cancellationToken);
        var games = entries
            .Select(entry => (entry.Path, Name: NavigationLabel.Resolve(entry, localizerFactory), Face: faces.GetValueOrDefault(entry.Path.Trim('/')) ?? GameFace.None))
            .Select(game => new GamesMenuGame(game.Path.Trim('/'), game.Name, game.Path, game.Face.ImageKey, game.Face.Tint, game.Face.FillsTile, game.Face.LightHue))
            .ToList();
        var light = games.Find(game => game.Path == hub)?.LightHue ?? GameFace.NeutralLightHue;

        // The explicit path: the Razor Pages view search does not look in Components/ by itself.
        return View("/Components/GamesMenu/OtherGames.cshtml", (light, games.FindAll(game => game.Path != hub)));
    }
}
