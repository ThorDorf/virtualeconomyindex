using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Data.Queries.Catalogue;
using VirtualEconomyIndex.Domain.Catalogue;
using VirtualEconomyIndex.Web.Components.Formatting;
using VirtualEconomyIndex.Web.Components.ItemGraphTile;
using VirtualEconomyIndex.Web.Pages.ItemPriceLists.Cards;
using VirtualEconomyIndex.Web.Pages.Items.Surprise;
using VirtualEconomyIndex.Web.Pages.Support;
using VirtualEconomyIndex.Web.Pages.Tools.Shared;
using VirtualEconomyIndex.Web.Pages.Tools.TradeUpCalculator;
using VirtualEconomyIndex.Web.Pages.TradingCardLists.List;
using VirtualEconomyIndex.Web.Pages.Updates.List;

namespace VirtualEconomyIndex.Web.Pages.Games.Hub;

/// <summary>
/// Gathers the other pages of a game into one row. Three kinds of section only lead to pages, the price brackets, the price
/// lists and the lists of cards; their links move here, and the page keeps every link it had.
/// </summary>
public sealed class GameHubMoreBuilder(
    IDisplayFormatter formatter,
    UpdateTiles updateTiles,
    ToolCatalogue tools,
    IOptions<PlacePictureOptions> placePictures,
    IStringLocalizer<GameHubModel> text,
    IOptions<GameHubOptions> options)
{
    /// <summary>Whether a section shows nothing but links to other pages.</summary>
    public static bool IsListOfPages(RenderedPageSection section)
    {
        ArgumentNullException.ThrowIfNull(section);
        return section.Model is IReadOnlyList<ItemGraphTileContent> or IReadOnlyList<PriceListCardGroup> or TradingCardListsSectionModel;
    }

    public async Task<IReadOnlyList<GameHubMoreTile>> BuildAsync(
        GameHubReadModel hub,
        IReadOnlyList<RenderedPageSection> sections,
        string? moversPath,
        GameHubIndexReadModel? index,
        string? surpriseImageKey,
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

        if (index?.Value is { } value)
        {
            tiles.Add(Tile(index.Name, $"/indexes/{index.Slug}/", null, formatter.FormatIndexValue(value)));
        }

        if (options.Value.GamesWithCases.Contains(slug, StringComparer.Ordinal) && hub.NewestContainers.Count > 0)
        {
            tiles.Add(Tile(text["MoreCases"].Value, GameHubPaths.Cases(slug), hub.NewestContainers.FirstOrDefault(container => container.ImageSourceUrl is not null)?.ImageSourceUrl));
        }

        if (tools.Find(slug, TradeUpCalculatorToolDescriptor.Slug) is not null)
        {
            tiles.Add(Tile(text["MoreTradeUp"].Value, $"/{slug}/tools/{TradeUpCalculatorToolDescriptor.Slug}/", placePictures.Value.Find(TradeUpCalculatorToolDescriptor.Slug)));
        }

        foreach (var section in sections)
        {
            switch (section.Model)
            {
                case IReadOnlyList<ItemGraphTileContent> brackets:
                    tiles.AddRange(brackets.Where(bracket => bracket.Url is not null).Select(bracket => Tile(bracket.Name, bracket.Url!, bracket.ImageKey)));
                    break;
                case IReadOnlyList<PriceListCardGroup> groups:
                    // What a goal costs says something beside its name; the move of one item in a list does not.
                    tiles.AddRange(groups.SelectMany(group => group.Cards, (group, card) => Tile(
                        card.Name, card.Url, card.ImageKey, group.Key == PriceListCardsSection.TrainingKey || card.ImageKey is null ? card.Figure : null)));
                    break;
            }
        }

        if (sections.Select(section => section.Model).OfType<TradingCardListsSectionModel>().FirstOrDefault() is { } cardLists)
        {
            tiles.AddRange(cardLists.Tiles.Select(tile => Tile(tile.Name, tile.Path, tile.ImageKey)));
        }

        var updates = await updateTiles.ReadAsync(slug, cancellationToken);
        if (updates.Count > 0)
        {
            var pictures = await updateTiles.BuildAsync(updates, cancellationToken);
            tiles.Add(Tile(text["MoreUpdates"].Value, UpdatePaths.List(slug), pictures.FirstOrDefault(update => !string.IsNullOrWhiteSpace(update.Content.ImageKey))?.Content.ImageKey));
        }

        // A row with nothing but a random item in it would look broken.
        if (tiles.Count > 0)
        {
            tiles.Add(Tile(text["MoreSurprise"].Value, SurpriseMeEndpointModule.PathFor(slug), surpriseImageKey));
        }

        if (tiles.Count < options.Value.MoreMinimumTileCount)
        {
            return [];
        }

        return tiles;
    }

    private static GameHubMoreTile Tile(string name, string url, string? imageKey, string? figure = null)
    {
        var picture = string.IsNullOrWhiteSpace(imageKey) ? null : ItemDrawing.RealPicture(imageKey);
        return new GameHubMoreTile(name, url, picture, figure);
    }
}
