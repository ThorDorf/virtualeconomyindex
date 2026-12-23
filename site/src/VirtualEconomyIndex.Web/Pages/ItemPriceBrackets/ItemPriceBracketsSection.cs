using System.Globalization;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Web.Components.ItemGraphTile;
using VirtualEconomyIndex.Web.Features.Images;
using VirtualEconomyIndex.Web.Pages.Games.Hub;
using VirtualEconomyIndex.Web.Pages.Support;

namespace VirtualEconomyIndex.Web.Pages.ItemPriceBrackets;

/// <summary>The lists within a budget on the start page of the game, each with the picture of its first item. Null for a game without.</summary>
public sealed class ItemPriceBracketsSection(
    ItemPriceBracketReader reader,
    ItemPriceBracketNames names,
    IItemPictureColour pictureColour,
    IOptions<ItemPriceBracketOptions> options,
    IStringLocalizer<ItemPriceBracketModel> text) : IPageSection<GameHubContext>
{
    public int Order => 450;

    public string PartialPath => "~/Pages/ItemPriceBrackets/_ItemPriceBrackets.cshtml";

    public async ValueTask<object?> BuildModelAsync(GameHubContext context, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(context);
        var gameSlug = context.Hub.Game.Slug;
        var tiles = new List<ItemGraphTileContent>();
        foreach (var listSlug in options.Value.SlugsOf(gameSlug).Where(listSlug => options.Value.Games[gameSlug][listSlug].IsOnGamePage))
        {
            if (await reader.ReadAsync(gameSlug, listSlug, cancellationToken) is { } list)
            {
                var first = list.Items[0];
                tiles.Add(new ItemGraphTileContent(
                    names.HeadingOf(list),
                    ItemPriceBracketOptions.PathOf(gameSlug, listSlug),
                    first.ImageSourceUrl,
                    pictureColour.GetHueStep(first.ImageSourceUrl, gameSlug),
                    Caption: text["TileCaption", list.TotalCount.ToString(CultureInfo.InvariantCulture)].Value));
            }
        }

        return tiles.Count == 0 ? null : tiles;
    }
}
