using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Web.Components.ChoiceControl;
using VirtualEconomyIndex.Web.Components.ItemGraphTile;
using VirtualEconomyIndex.Web.Pages.ItemPriceLists.List;
using VirtualEconomyIndex.Web.Pages.Items.Item;
using VirtualEconomyIndex.Web.Pages.Support;

namespace VirtualEconomyIndex.Web.Pages.Items.PriceLists;

/// <summary>
/// Where to go next from an item of a game with price lists (task EXP-010): the big items of the list the item is on, or of the
/// most traded items when it is on none, and links to every list.
/// </summary>
public sealed class PriceListsSection(
    ItemPriceListReader reader,
    IOptions<ItemPriceListOptions> options,
    IOptions<ItemPageOptions> itemPageOptions,
    IStringLocalizer<ItemPriceListModel> text,
    IStringLocalizer<PriceListsSection> sectionText) : IPageSection<ItemPageContext>
{
    private const int MaximumItems = 3;

    public int Order => 1150;

    public string PartialPath => "~/Pages/Items/PriceLists/_PriceLists.cshtml";

    public async ValueTask<object?> BuildModelAsync(ItemPageContext context, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(context);
        var gameSlug = context.Item.Game.Slug;
        var name = context.Item.Item.Name;
        if (!options.Value.Games.TryGetValue(gameSlug, out var game) || game.Lists.Count == 0)
        {
            return null;
        }

        var lists = game.Lists
            .OrderByDescending(list => list.Value.Items.Any(item => string.Equals(item.Name, name, StringComparison.OrdinalIgnoreCase)))
            .ThenBy(list => list.Value.SortOrder)
            .Select(list => list.Key)
            .ToList();
        var list = await reader.ReadAsync(gameSlug, lists[0], cancellationToken);
        var items = (list?.Rows ?? [])
            .Where(row => row.UrlPath is not null && row.Closes.Count > 1 && !string.Equals(row.Name, name, StringComparison.OrdinalIgnoreCase))
            .Take(MaximumItems)
            .Select(row => new ItemGraphTileContent(
                row.Name,
                row.UrlPath!,
                TintHue: itemPageOptions.Value.GameTints.TryGetValue(gameSlug, out var tint) ? tint : null,
                Price: row.Price,
                ChangePercent: row.ChangeYearPercent,
                DailyCloses: [.. row.Closes.Select(close => close.Price)]))
            .ToList();

        return new PriceListsSectionModel(
            text.OfList(gameSlug, lists[0], "LinkText").Value,
            sectionText["Note"].Value,
            items,
            text["OtherListsHeading"].Value,
            [.. lists.Select(slug => new ChoiceItem(text.OfList(gameSlug, slug, "LinkText").Value, ItemPriceListReader.PathOf(gameSlug, slug)))]);
    }
}
