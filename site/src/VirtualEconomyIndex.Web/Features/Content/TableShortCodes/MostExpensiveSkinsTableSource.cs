using VirtualEconomyIndex.Data.Queries.Content;
using VirtualEconomyIndex.Domain.Catalogue;
using VirtualEconomyIndex.Web.Features.Content.ShortCodes;
using VirtualEconomyIndex.Web.Pages.Items.Item;

namespace VirtualEconomyIndex.Web.Features.Content.TableShortCodes;

/// <summary>
/// <c>{{table:most-expensive-skins:count}}</c>: the most expensive weapon skins, knives and gloves, each with its dearest version.
/// The same ranking as the figures of the statistics page, so without the stickers that <c>{{table:most-expensive:all:count}}</c> lists.
/// </summary>
public sealed class MostExpensiveSkinsTableSource(IStatisticsQuery statisticsQuery, TableBlockFactory table) : ITableShortCodeSource
{
    private const string GameSlug = "cs2";

    public string Key => "most-expensive-skins";

    public async ValueTask<TableBlockViewModel?> BuildAsync(IReadOnlyList<string> arguments, ShortCodeContext context, CancellationToken cancellationToken)
    {
        if (arguments.Count != 1 || !table.TryParseCount(arguments[0], out var count) || table.GameSlug(context) != GameSlug)
        {
            return null;
        }

        var items = await statisticsQuery.GetMostExpensiveSkinsAsync(count, cancellationToken);
        return new TableBlockViewModel(
            table.Text("MostExpensiveSkinsCaption"),
            [
                table.TextColumn("Item"),
                table.NumberColumn("ReferencePrice"),
                table.NumberColumn("MarketplaceCount", priority: 2),
            ],
            [.. items.Select(item => TableBlockFactory.Row(
                table.IsStale(item.Price),
                ("Item", table.Link(Name(item), ItemPageBodyBuilder.ItemPath(GameSlug, item.ItemSlug))),
                ("ReferencePrice", table.Money(item.Price)),
                ("MarketplaceCount", table.Count(item.MarketplaceCount))))],
            table.SourceNote("ReferencePriceSource", items.Select(item => (DateTime?)item.Price.ObservedAtUtc)));
    }

    private string Name(StatisticsExpensiveItemReadModel item) =>
        VariantLabels.Shown(item.VariantLabel) is { } label ? table.Text("ItemWithVariant", item.ItemName, label) : item.ItemName;
}
