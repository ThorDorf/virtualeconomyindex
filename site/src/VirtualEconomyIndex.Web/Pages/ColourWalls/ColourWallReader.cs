using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Data.Queries.Catalogue;
using VirtualEconomyIndex.Web.Components.ColourWall;
using VirtualEconomyIndex.Web.Components.Formatting;
using VirtualEconomyIndex.Web.Pages.Games.Hub;

namespace VirtualEconomyIndex.Web.Pages.ColourWalls;

/// <summary>Builds the colour wall of a game from <see cref="IColourWallQuery"/>, for the game page and for the list of that category.</summary>
public sealed class ColourWallReader(
    IColourWallQuery query, IDisplayFormatter formatter, IStringLocalizer<ColourWallReader> text, IOptions<ColourWallOptions> options)
{
    /// <summary>The wall for the page of the game, with a link to the whole list; null when the game has none.</summary>
    public async Task<ColourWallContent?> ReadForGameAsync(string gameSlug, CancellationToken cancellationToken) =>
        options.Value.Games.GetValueOrDefault(gameSlug) is { } game
            && await ReadAsync(gameSlug, game, cancellationToken) is { } wall
            ? wall with { AllItemsText = text["AllItemsText." + gameSlug].Value, AllItemsUrl = GameHubPaths.Category(gameSlug, game.CategoryPath) }
            : null;

    /// <summary>The wall for the list of a category; null when that category is not the wall of its game.</summary>
    public async Task<ColourWallContent?> ReadForCategoryAsync(string gameSlug, string categoryPath, CancellationToken cancellationToken) =>
        options.Value.Games.GetValueOrDefault(gameSlug) is { } game && game.CategoryPath == categoryPath
            ? await ReadAsync(gameSlug, game, cancellationToken)
            : null;

    private async Task<ColourWallContent?> ReadAsync(string gameSlug, ColourWallGameOptions game, CancellationToken cancellationToken)
    {
        var tiles = (await query.GetAsync(gameSlug, game.CategoryPath, cancellationToken))
            .Select(item => new ColourWallTile(
                ShortName(item.Name, game), item.PagePath, item.Price, formatter.FormatPrice(item.Price), ItemColour.From(item.Colour)!))
            .ToList();
        return tiles.Count < options.Value.MinimumItems
            ? null
            : new ColourWallContent(
                text["Heading." + gameSlug].Value,
                tiles,
                text["Lead." + gameSlug, tiles[0].Name, tiles[0].PriceText, tiles[^1].Name, tiles[^1].PriceText].Value);
    }

    private static string ShortName(string name, ColourWallGameOptions game)
    {
        var start = name.StartsWith(game.NamePrefix, StringComparison.Ordinal) ? game.NamePrefix.Length : 0;
        var end = name.EndsWith(game.NameSuffix, StringComparison.Ordinal) ? name.Length - game.NameSuffix.Length : name.Length;
        return end > start ? name[start..end] : name;
    }
}
