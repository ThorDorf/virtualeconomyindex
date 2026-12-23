using VirtualEconomyIndex.Data.Queries.Pricing;
using VirtualEconomyIndex.Web.Components.Formatting;
using VirtualEconomyIndex.Web.Features.Content.InlineShortCodes;
using VirtualEconomyIndex.Web.Features.Content.ShortCodes;

namespace VirtualEconomyIndex.Web.Features.Content.TableShortCodes;

/// <summary><c>{{table:stattrak-premium-by-price}}</c>: what StatTrak typically adds to a cheap and to an expensive item.</summary>
public sealed class StatTrakPremiumByPriceTableSource(IStatTrakPriceQuery query, IDisplayFormatter formatter, TableBlockFactory table) : ITableShortCodeSource
{
    public string Key => "stattrak-premium-by-price";

    public async ValueTask<TableBlockViewModel?> BuildAsync(IReadOnlyList<string> arguments, ShortCodeContext context, CancellationToken cancellationToken)
    {
        if (arguments.Count != 0)
        {
            return null;
        }

        var gameSlug = table.GameSlug(context);
        var pairs = await query.GetAsync(gameSlug, table.Options.MinimumMarketplaceCount(gameSlug), cancellationToken);
        var steps = table.Options.StatTrakPriceSteps;
        var groups = pairs
            .GroupBy(pair => steps.Count(step => pair.NormalPrice >= step))
            .Where(group => group.Count() >= table.Options.MinimumStatTrakPairs)
            .OrderBy(group => group.Key)
            .ToList();
        return groups.Count == 0
            ? null
            : new TableBlockViewModel(
                table.Text("StatTrakByPriceCaption"),
                [
                    table.TextColumn("PriceWithoutStatTrak"),
                    table.NumberColumn("TypicalDifference"),
                    table.NumberColumn("CheaperWithStatTrak"),
                    table.NumberColumn("SkinsCompared", priority: 2),
                ],
                [.. groups.Select(group => TableBlockFactory.Row(
                    stale: false,
                    ("PriceWithoutStatTrak", table.Plain(PriceStep(steps, group.Key))),
                    ("TypicalDifference", table.Change(StatTrakStatistics.TypicalPremiumPercent(group))),
                    ("CheaperWithStatTrak", table.Percent(StatTrakStatistics.CheaperSharePercent(group))),
                    ("SkinsCompared", table.Count(group.Count()))))],
                table.SourceNote("ReferencePriceSource", pairs.Select(pair => (DateTime?)pair.CalculatedAtUtc)));
    }

    /// <summary>"Under $1.00", "$1.00 to $10.00" or "$500.00 and more".</summary>
    private string PriceStep(IList<decimal> steps, int position) => position switch
    {
        _ when steps.Count == 0 => table.Text("PriceStepAll"),
        0 => table.Text("PriceStepUnder", formatter.FormatPrice(steps[0])),
        _ when position == steps.Count => table.Text("PriceStepFrom", formatter.FormatPrice(steps[^1])),
        _ => table.Text("PriceStepBetween", formatter.FormatPrice(steps[position - 1]), formatter.FormatPrice(steps[position])),
    };
}
