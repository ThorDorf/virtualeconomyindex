using Microsoft.AspNetCore.Mvc;
using VirtualEconomyIndex.Data.Queries.Catalogue;
using VirtualEconomyIndex.Web.Components.Formatting;
using VirtualEconomyIndex.Web.Components.ItemGraphTile;
using VirtualEconomyIndex.Web.Features.Images;

namespace VirtualEconomyIndex.Web.Components.GameTiles;

/// <summary>
/// Every released game as a tile with the item that stands for it. A list without rows shows it, because an empty page
/// shows something to look at instead of explaining itself.
/// </summary>
public sealed class GameTilesViewComponent(
    IGameListQuery gameListQuery,
    IGameShowpieceQuery gameShowpieceQuery,
    IItemPictureColour pictureColour,
    IDisplayFormatter displayFormatter) : ViewComponent
{
    public async Task<IViewComponentResult> InvokeAsync(string heading)
    {
        var cancellationToken = HttpContext.RequestAborted;
        var games = (await gameListQuery.GetAsync(cancellationToken)).Games;
        var showpieces = (await gameShowpieceQuery.GetAsync(cancellationToken)).ToDictionary(showpiece => showpiece.GameSlug, StringComparer.Ordinal);
        var tiles = games.Select(game =>
        {
            var showpiece = showpieces.GetValueOrDefault(game.Slug);
            return new ItemGraphTileContent(
                game.Name,
                $"/{game.Slug}/",
                showpiece?.ImageSourceUrl,
                pictureColour.GetHueStep(showpiece?.ImageSourceUrl, game.Slug))
            {
                Note = showpiece?.ItemName,
                ValueText = showpiece is null ? null : displayFormatter.FormatPrice(showpiece.Price, showpiece.CurrencyCode),
            };
        }).ToList();

        // The explicit path: the Razor Pages view search does not look in Components/ by itself.
        return View("/Components/GameTiles/Default.cshtml", new GameTilesViewModel(heading, tiles));
    }
}
