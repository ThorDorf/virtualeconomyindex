using VirtualEconomyIndex.Data.Queries.Pricing;
using VirtualEconomyIndex.Web.Features.Content.ShortCodes;

namespace VirtualEconomyIndex.Web.Features.Content.TableShortCodes;

/// <summary>
/// <c>{{table:premium:stattrak:count}}</c>: the items StatTrak makes most expensive in percent.
/// <c>{{table:premium:stattrak-cheaper:count}}</c>: the most expensive items that cost clearly less with StatTrak than without.
/// </summary>
public sealed class StatTrakPremiumTableSource(IStatTrakPriceQuery query, TableBlockFactory table) : ITableShortCodeSource
{
    public string Key => "premium";

    public async ValueTask<TableBlockViewModel?> BuildAsync(IReadOnlyList<string> arguments, ShortCodeContext context, CancellationToken cancellationToken)
    {
        if (arguments.Count != 2 || arguments[0] is not ("stattrak" or "stattrak-cheaper") || !table.TryParseCount(arguments[1], out var count))
        {
            return null;
        }

        var gameSlug = table.GameSlug(context);
        var pairs = (await query.GetAsync(gameSlug, table.Options.MinimumMarketplaceCount(gameSlug), cancellationToken))
            .Where(pair => pair.NormalPrice >= table.Options.MinimumStatTrakListPrice);
        var isCheaper = arguments[0] == "stattrak-cheaper";
        var rows = (isCheaper ? pairs.Where(pair => pair.PremiumPercent <= -table.Options.MinimumStatTrakSavingPercent) : pairs.OrderByDescending(pair => pair.PremiumPercent))
            .DistinctBy(pair => pair.ItemName)
            .Take(count)
            .ToList();
        return rows.Count == 0
            ? null
            : new TableBlockViewModel(
                table.Text(isCheaper ? "StatTrakCheaperCaption" : "StatTrakPremiumCaption"),
                [
                    table.TextColumn("Item"),
                    table.NumberColumn("PriceWithoutStatTrak"),
                    table.NumberColumn("PriceWithStatTrak"),
                    table.NumberColumn("Difference"),
                ],
                [.. rows.Select(pair => TableBlockFactory.Row(
                    stale: false,
                    ("Item", table.Link(table.Text("ItemWithVariant", pair.ItemName, pair.VariantLabel), pair.ItemPagePath)),
                    ("PriceWithoutStatTrak", table.Money(pair.NormalPrice)),
                    ("PriceWithStatTrak", table.Money(pair.StatTrakPrice)),
                    ("Difference", table.Change(pair.PremiumPercent))))],
                table.SourceNote("ReferencePriceSource", rows.Select(pair => (DateTime?)pair.CalculatedAtUtc)));
    }
}
