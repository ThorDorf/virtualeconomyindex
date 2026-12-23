using VirtualEconomyIndex.Web.Components.Formatting;
using VirtualEconomyIndex.Web.Features.Content.ShortCodes;

namespace VirtualEconomyIndex.Web.Features.Content.TableShortCodes;

/// <summary>
/// <c>{{table:high-alchemy:count}}</c>: the first items of <see cref="HighAlchemyRanking"/>.
/// </summary>
public sealed class HighAlchemyTableSource(
    HighAlchemyRanking ranking,
    IDisplayFormatter formatter,
    TableBlockFactory table) : ITableShortCodeSource
{
    public string Key => "high-alchemy";

    public async ValueTask<TableBlockViewModel?> BuildAsync(IReadOnlyList<string> arguments, ShortCodeContext context, CancellationToken cancellationToken)
    {
        var gameSlug = table.GameSlug(context);
        if (arguments.Count != 1
            || !table.TryParseCount(arguments[0], out var count)
            || await ranking.GetAsync(gameSlug, cancellationToken) is not var (alchemy, rules, entries))
        {
            return null;
        }

        var rows = entries.Take(count).ToList();
        return rows.Count == 0
            ? null
            : new TableBlockViewModel(
                table.Text("HighAlchemyCaption"),
                [
                    table.TextColumn("Item"),
                    table.NumberColumn("ProfitPerCast"),
                    table.NumberColumn("ProfitPerBuyLimit"),
                    table.NumberColumn("Price", priority: 2),
                    table.NumberColumn("AlchemyValue", priority: 2),
                    table.NumberColumn("BuyLimit", priority: 2),
                ],
                [.. rows.Select(row => TableBlockFactory.Row(
                    stale: false,
                    ("Item", table.Link(row.Item.Name, row.Item.ItemPagePath)),
                    ("ProfitPerCast", table.Money(row.Item.ProfitPerCast)),
                    ("ProfitPerBuyLimit", table.CompactMoney(row.Item.ProfitPerCast * row.Casts)),
                    ("Price", table.Money(row.Item.Price)),
                    ("AlchemyValue", table.Money(row.Item.AlchemyValue)),
                    ("BuyLimit", table.Count(row.Item.BuyLimit!.Value))))],
                table.Text(
                    "HighAlchemySource",
                    rules.RuneName.ToLowerInvariant(),
                    formatter.FormatPrice(alchemy.RunePrice),
                    formatter.FormatDateTime(new DateTimeOffset(alchemy.CalculatedAtUtc))));
    }
}
