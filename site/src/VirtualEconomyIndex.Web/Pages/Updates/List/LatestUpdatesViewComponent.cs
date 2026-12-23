using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Web.Pages.EditorialSupport.Showcase;

namespace VirtualEconomyIndex.Web.Pages.Updates.List;

/// <summary>The latest update pages of a game with a link to all of them; nothing while the game has none.</summary>
public sealed class LatestUpdatesViewComponent(UpdateTiles updateTiles, IOptions<UpdatesListOptions> options) : ViewComponent
{
    public async Task<IViewComponentResult> InvokeAsync(string gameSlug)
    {
        ArgumentException.ThrowIfNullOrEmpty(gameSlug);

        var updates = await updateTiles.ReadAsync(gameSlug, HttpContext.RequestAborted);
        var tiles = await updateTiles.BuildAsync([.. updates.Take(options.Value.MaximumLatestEntries)], HttpContext.RequestAborted);
        return tiles.Count == 0
            ? Content(string.Empty)
            : View("/Pages/Updates/List/_LatestUpdates.cshtml", new LatestUpdatesViewModel(UpdatePaths.List(gameSlug), tiles));
    }
}

/// <summary>The path of the full list and the tiles to show.</summary>
public sealed record LatestUpdatesViewModel(string ListPath, IReadOnlyList<EditorialTile> Tiles);
