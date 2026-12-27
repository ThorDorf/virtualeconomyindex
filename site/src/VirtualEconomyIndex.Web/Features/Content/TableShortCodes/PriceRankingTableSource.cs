using VirtualEconomyIndex.Data.Queries.Pricing;
using VirtualEconomyIndex.Web.Components.DataTable;
using VirtualEconomyIndex.Web.Features.Affiliates.Links;
using VirtualEconomyIndex.Web.Features.Affiliates.Redirect;
using VirtualEconomyIndex.Web.Features.Content.InlineShortCodes;
using VirtualEconomyIndex.Web.Features.Content.ShortCodes;
using VirtualEconomyIndex.Web.Pages.Items.Item;

namespace VirtualEconomyIndex.Web.Features.Content.TableShortCodes;

/// <summary>
/// The shared part of <c>{{table:cheapest:category:count}}</c> and <c>{{table:most-expensive:category:count}}</c>. The category is
/// its path, or <c>all</c>. Each item is listed once, with the variant that ranks first.
/// </summary>
public abstract class PriceRankingTableSource(
    PriceRankingDirection direction,
    IPriceRankingQuery query,
    IOutboundMarketplaceLinkBuilder linkBuilder,
    InlineValueHtml values,
    TableBlockFactory table) : ITableShortCodeSource
{
    private const string EveryCategory = "all";

    /// <summary>The slugs of the ordinary variant of an item, whose label says nothing to a reader.</summary>
    private static readonly string[] OrdinaryVariantSlugs = ["standard", "normal-quality"];

    public abstract string Key { get; }

    /// <summary>True when the first argument is a part of the name of the items instead of a category.</summary>
    protected virtual bool RanksByName => false;

    public async ValueTask<TableBlockViewModel?> BuildAsync(IReadOnlyList<string> arguments, ShortCodeContext context, CancellationToken cancellationToken)
    {
        if (arguments.Count != 2 || string.IsNullOrWhiteSpace(arguments[0]) || !table.TryParseCount(arguments[1], out var count))
        {
            return null;
        }

        var gameSlug = table.GameSlug(context);
        var ranking = await query.GetAsync(
            new PriceRankingRequest(
                gameSlug,
                RanksByName || arguments[0] == EveryCategory ? null : arguments[0],
                direction,
                table.Options.MinimumMarketplaceCount(gameSlug),
                count,
                RanksByName ? arguments[0] : null),
            cancellationToken);
        if (ranking is null || ranking.Rows.Count == 0)
        {
            return null;
        }

        // A game with one exchange has one price, so where the lowest one is asked is not a question.
        var showsMarketplace = ranking.Rows.Any(row => row.MarketplaceCount > 1);
        var columns = Columns(showsMarketplace).Where(column => !IsEmptyChange(column.Key, ranking.Rows)).ToList();
        var columnKeys = columns.Select(column => column.Key).ToHashSet();
        return new TableBlockViewModel(
            ranking.CategoryName is null ? table.Text(direction + (RanksByName ? "NamedCaption" : "Caption")) : table.Text(direction + "CategoryCaption", ranking.CategoryName),
            columns,
            [.. ranking.Rows.Select(row => WithOnlyColumns(Row(row, showsMarketplace), columnKeys))],
            table.SourceNote(
                showsMarketplace ? "PriceRankingSource" : "SingleSourcePriceSource",
                ranking.Rows.Select(row => (DateTime?)row.ReferencePrice.ObservedAtUtc)));
    }

    /// <summary>A game that has just been added has no older prices yet; a column of dashes would say nothing.</summary>
    private static bool IsEmptyChange(string columnKey, IReadOnlyList<PriceRankingRowReadModel> rows) => columnKey switch
    {
        "Change7Days" => rows.All(row => row.ChangePercent7Days is null),
        "Change30Days" => rows.All(row => row.ChangePercent30Days is null),
        _ => false,
    };

    private static DataTableRow WithOnlyColumns(DataTableRow row, HashSet<string> columnKeys) =>
        row with { Cells = row.Cells.Where(cell => columnKeys.Contains(cell.Key)).ToDictionary() };

    private IEnumerable<ColumnDefinition> Columns(bool showsMarketplace)
    {
        yield return table.TextColumn("Item");
        if (showsMarketplace && direction == PriceRankingDirection.Cheapest)
        {
            yield return table.NumberColumn("LowestPrice");
            yield return table.TextColumn("AskedOn");
            yield return table.NumberColumn("ReferencePrice", priority: 2);
        }
        else
        {
            yield return table.NumberColumn("ReferencePrice");
            yield return table.NumberColumn("Change7Days", priority: 2);
        }

        yield return table.NumberColumn("Change30Days", priority: showsMarketplace ? 2 : 1);
    }

    private DataTableRow Row(PriceRankingRowReadModel row, bool showsMarketplace)
    {
        var name = OrdinaryVariantSlugs.Contains(row.VariantSlug) ? row.ItemName : table.Text("ItemWithVariant", row.ItemName, row.VariantLabel);
        var item = ("Item", table.Link(name, row.ItemPagePath is null ? null : ItemPageBodyBuilder.VersionPath(row.ItemPagePath, row.VariantLabel, row.VariantSlug)));
        var referencePrice = ("ReferencePrice", showsMarketplace ? table.Money(row.ReferencePrice) : table.CompactMoney(row.ReferencePrice.Amount));
        var change30Days = ("Change30Days", table.Change(row.ChangePercent30Days));
        var isStale = table.IsStale(row.ReferencePrice);
        if (!showsMarketplace || direction != PriceRankingDirection.Cheapest)
        {
            return TableBlockFactory.Row(isStale, item, referencePrice, ("Change7Days", table.Change(row.ChangePercent7Days)), change30Days);
        }

        var marketplace = row is { LowestPrice.MarketplaceName: { } marketplaceName, LowestMarketplaceSlug: { } marketplaceSlug }
            ? values.MarketplaceLink(marketplaceName, linkBuilder.Build(marketplaceSlug, row.ItemSlug, row.VariantSlug, AffiliatePlacement.ComparisonTable))
            : table.Money((decimal?)null);
        return TableBlockFactory.Row(isStale, item, ("LowestPrice", table.Money(row.LowestPrice)), ("AskedOn", marketplace), referencePrice, change30Days);
    }
}
