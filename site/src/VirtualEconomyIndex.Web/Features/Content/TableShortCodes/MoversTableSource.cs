using VirtualEconomyIndex.Data.Queries.Pricing;
using VirtualEconomyIndex.Domain.Indexes;
using VirtualEconomyIndex.Web.Features.Content.ShortCodes;
using VirtualEconomyIndex.Web.Pages.Items.Item;

namespace VirtualEconomyIndex.Web.Features.Content.TableShortCodes;

/// <summary><c>{{table:movers:gainers|losers:24h|7d|30d:count}}</c>: the largest price changes of the window.</summary>
public sealed class MoversTableSource(IMoversQuery moversQuery, TableBlockFactory table) : ITableShortCodeSource
{
    public string Key => "movers";

    public async ValueTask<TableBlockViewModel?> BuildAsync(IReadOnlyList<string> arguments, ShortCodeContext context, CancellationToken cancellationToken)
    {
        if (arguments.Count != 3 || !table.TryParseCount(arguments[2], out var count))
        {
            return null;
        }

        MoversDirection? direction = arguments[0] switch { "gainers" => MoversDirection.Gainers, "losers" => MoversDirection.Losers, _ => null };
        var windowKey = arguments[1] switch { "24h" => MoversWindowKeys.Hours24, "7d" => MoversWindowKeys.Days7, "30d" => MoversWindowKeys.Days30, _ => null };
        if (direction is null || windowKey is null)
        {
            return null;
        }

        var gameSlug = table.GameSlug(context);
        var movers = await moversQuery.GetAsync(gameSlug, windowKey, direction.Value, cancellationToken);
        if (movers is null)
        {
            return null;
        }

        return new TableBlockViewModel(
            table.Text(direction == MoversDirection.Gainers ? "GainersCaption" : "LosersCaption", table.Text("Window" + arguments[1])),
            [
                table.TextColumn("Item"),
                table.NumberColumn("ReferencePrice"),
                table.NumberColumn("Change"),
            ],
            [.. movers.Rows.Take(count).Select(row => TableBlockFactory.Row(
                table.IsStale(row.Price),
                ("Item", table.Link(table.Text("ItemWithVariant", row.ItemName, row.VariantLabel), row.ContainerUrlPath ?? ItemPageBodyBuilder.ItemPath(gameSlug, row.ItemSlug))),
                ("ReferencePrice", table.Money(row.Price)),
                ("Change", table.Change(row.ChangePercent))))],
            table.SourceNote("ReferencePriceSource", [movers.CalculatedAtUtc]));
    }
}
