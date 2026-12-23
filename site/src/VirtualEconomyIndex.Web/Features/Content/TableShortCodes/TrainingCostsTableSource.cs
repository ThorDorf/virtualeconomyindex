using VirtualEconomyIndex.Web.Features.Content.ShortCodes;
using VirtualEconomyIndex.Web.Pages.ItemPriceLists.List;

namespace VirtualEconomyIndex.Web.Features.Content.TableShortCodes;

/// <summary><c>{{table:training-costs:list:count}}</c>: what the highest level of a skill costs with each method of its price list.</summary>
public sealed class TrainingCostsTableSource(ItemPriceListMethodComparer comparer, TableBlockFactory table) : ITableShortCodeSource
{
    public string Key => "training-costs";

    public async ValueTask<TableBlockViewModel?> BuildAsync(IReadOnlyList<string> arguments, ShortCodeContext context, CancellationToken cancellationToken)
    {
        if (arguments.Count != 2 || !table.TryParseCount(arguments[1], out var count))
        {
            return null;
        }

        var comparison = await comparer.CompareAsync(table.GameSlug(context), arguments[0], cancellationToken);
        return comparison is null
            ? null
            : new TableBlockViewModel(
                table.Text("TrainingCostsCaption"),
                [table.TextColumn("Method"), table.NumberColumn("CostOfHighestLevel"), table.TextColumn("WhatItTakes", priority: 2)],
                [.. comparison.Bars.Take(count).Select(bar => TableBlockFactory.Row(
                    stale: false,
                    ("Method", table.Plain(bar.Name)),
                    ("CostOfHighestLevel", table.Plain(bar.CostText)),
                    ("WhatItTakes", table.Plain(bar.Note))))],
                comparison.Note);
    }
}
