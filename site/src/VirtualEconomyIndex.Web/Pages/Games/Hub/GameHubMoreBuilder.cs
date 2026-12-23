using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Data.Queries.Catalogue;
using VirtualEconomyIndex.Domain.Catalogue;
using VirtualEconomyIndex.Web.Components.ItemGraphTile;
using VirtualEconomyIndex.Web.Features.Images;
using VirtualEconomyIndex.Web.Pages.ItemPriceLists.Cards;
using VirtualEconomyIndex.Web.Pages.Items.Surprise;
using VirtualEconomyIndex.Web.Pages.Support;
using VirtualEconomyIndex.Web.Pages.Updates.List;

namespace VirtualEconomyIndex.Web.Pages.Games.Hub;

/// <summary>
/// Gathers the other pages of a game into one row. Two kinds of section only lead to pages, the price brackets and the price
/// lists; their links move here, and the page keeps every link it had.
/// </summary>
public sealed class GameHubMoreBuilder(
    IItemPictureColour pictureColour,
    UpdateTiles updateTiles,
    IStringLocalizer<GameHubModel> text,
    IOptions<GameHubOptions> options)
{
    private const int HueStepCount = 12;
    private const int HueStepDistance = 5;

    /// <summary>Whether a section shows nothing but links to other pages.</summary>
    public static bool IsListOfPages(RenderedPageSection section)
    {
        ArgumentNullException.ThrowIfNull(section);
        return section.Model is IReadOnlyList<ItemGraphTileContent> or IReadOnlyList<PriceListCardGroup>;
    }

    public async Task<IReadOnlyList<GameHubMoreTile>> BuildAsync(
        GameHubReadModel hub,
        IReadOnlyList<RenderedPageSection> sections,
        string? moversPath,
        GameHubIndexStage? index,
        string? surpriseImageKey,
        bool hasSurprise,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(hub);
        ArgumentNullException.ThrowIfNull(sections);

        var slug = hub.Game.Slug;
        var tiles = new List<GameHubMoreTile>();
        if (moversPath is not null)
        {
            var mover = hub.Gainers.FirstOrDefault(candidate => !string.IsNullOrWhiteSpace(candidate.ImageSourceUrl));
            tiles.Add(Tile(text["MoreMovers"].Value, moversPath, mover?.ImageSourceUrl));
        }

        if (index?.ValueText is not null)
        {
            tiles.Add(Tile(index.Title, index.Path, null, index.ValueText));
        }

        if (options.Value.GamesWithCases.Contains(slug, StringComparer.Ordinal) && hub.NewestContainers.Count > 0)
        {
            tiles.Add(Tile(text["MoreCases"].Value, GameHubPaths.Cases(slug), hub.NewestContainers.FirstOrDefault(container => container.ImageSourceUrl is not null)?.ImageSourceUrl));
        }

        foreach (var section in sections)
        {
            switch (section.Model)
            {
                case IReadOnlyList<ItemGraphTileContent> brackets:
                    tiles.AddRange(brackets.Where(bracket => bracket.Url is not null).Select(bracket => Tile(bracket.Name, bracket.Url!, bracket.ImageKey)));
                    break;
                case IReadOnlyList<PriceListCardGroup> groups:
                    tiles.AddRange(groups.SelectMany(group => group.Cards).Select(card => Tile(card.Name, card.Url, null, card.Figure)));
                    break;
            }
        }

        var updates = await updateTiles.ReadAsync(slug, cancellationToken);
        if (updates.Count > 0)
        {
            tiles.Add(Tile(text["MoreUpdates"].Value, UpdatePaths.List(slug), null));
        }

        // A row with nothing but a random item in it would look broken.
        if (hasSurprise && tiles.Count > 0)
        {
            tiles.Add(Tile(text["MoreSurprise"].Value, SurpriseMeEndpointModule.PathFor(slug), surpriseImageKey));
        }

        if (tiles.Count < options.Value.MoreMinimumTileCount)
        {
            return [];
        }

        // One flat colour for each tile: that of its picture, and never that of its neighbour.
        for (var position = 0; position < tiles.Count; position++)
        {
            var before = position == 0 ? null : tiles[position - 1].TintHue;
            var hue = tiles[position].TintHue ?? position * HueStepDistance % HueStepCount;
            tiles[position] = tiles[position] with { TintHue = hue == before ? (hue + HueStepDistance) % HueStepCount : hue };
        }

        return tiles;
    }

    private GameHubMoreTile Tile(string name, string url, string? imageKey, string? figure = null)
    {
        var picture = string.IsNullOrWhiteSpace(imageKey) ? null : ItemDrawing.RealPicture(imageKey);
        return new GameHubMoreTile(name, url, pictureColour.GetHueStep(picture), picture, figure);
    }
}
