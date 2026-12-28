using Microsoft.AspNetCore.Mvc;
using VirtualEconomyIndex.Web.Components.Layout;
using VirtualEconomyIndex.Web.Components.Navigation;
using VirtualEconomyIndex.Web.Pages.Indexes;

namespace VirtualEconomyIndex.Web.Components.GamesMenu;

/// <summary>The way on at the foot of the page of a game: every other game with the week of its leading set.</summary>
public sealed class OtherGamesViewComponent(INavigationService navigationService, GameFaces gameFaces, GearSetReader gearSetReader, Microsoft.Extensions.Localization.IStringLocalizerFactory localizerFactory) : ViewComponent
{
    public async Task<IViewComponentResult> InvokeAsync()
    {
        var cancellationToken = HttpContext.RequestAborted;
        var entries = await navigationService.GetEntriesAsync(NavigationArea.HeaderGameMenu, cancellationToken);
        var hub = GameNavigation.HubOf(entries, ViewData[LayoutViewDataKeys.CurrentGameSlug] as string);
        var faces = await gameFaces.GetAsync(cancellationToken);
        var changes = (await gearSetReader.ReadAsync(cancellationToken)).Where(gearSetReader.IsLeading).DistinctBy(set => set.GameSlug).ToDictionary(set => set.GameSlug, set => set.ChangePercent, StringComparer.Ordinal);
        var games = entries
            .Where(entry => entry.Path != hub)
            .Select(entry => (Entry: entry, Slug: entry.Path.Trim('/')))
            .Select(game => (Game: game, Face: faces.GetValueOrDefault(game.Slug) ?? GameFace.None))
            .Select(game => (
                new GamesMenuGame(game.Game.Slug, NavigationLabel.Resolve(game.Game.Entry, localizerFactory), game.Game.Entry.Path, game.Face.ImageKey, game.Face.Tint, game.Face.FillsTile, game.Face.LightHue),
                changes.GetValueOrDefault(game.Game.Slug)))
            .ToList();

        // The explicit path: the Razor Pages view search does not look in Components/ by itself.
        return View("/Components/GamesMenu/OtherGames.cshtml", games);
    }
}
