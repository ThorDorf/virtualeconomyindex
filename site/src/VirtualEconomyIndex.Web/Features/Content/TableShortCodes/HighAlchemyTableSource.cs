using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Data.Queries.Pricing;
using VirtualEconomyIndex.Web.Components.Formatting;
using VirtualEconomyIndex.Web.Features.Content.ShortCodes;
using VirtualEconomyIndex.Web.Pages.ItemPriceLists.List;

namespace VirtualEconomyIndex.Web.Features.Content.TableShortCodes;

/// <summary>
/// <c>{{table:high-alchemy:count}}</c>: the items High Level Alchemy earns the most with until the buy limit starts again. An item
/// that is hardly traded is left out: a high profit per cast is worth nothing when nobody sells the item.
/// </summary>
public sealed class HighAlchemyTableSource(
    IHighAlchemyQuery query,
    IOptions<ItemPriceListOptions> listOptions,
    IDisplayFormatter formatter,
    TableBlockFactory table) : ITableShortCodeSource
{
    public string Key => "high-alchemy";

    public async ValueTask<TableBlockViewModel?> BuildAsync(IReadOnlyList<string> arguments, ShortCodeContext context, CancellationToken cancellationToken)
    {
        var gameSlug = table.GameSlug(context);
        if (arguments.Count != 1
            || !table.TryParseCount(arguments[0], out var count)
            || !table.Options.HighAlchemy.TryGetValue(gameSlug, out var rules)
            || !listOptions.Value.Games.TryGetValue(gameSlug, out var lists))
        {
            return null;
        }

        var alchemy = await query.GetAsync(
            new HighAlchemyRequest(gameSlug, rules.RuneName, [.. lists.VolumeSourceNames], listOptions.Value.VolumeWindowDays), cancellationToken);
        var maximumCasts = rules.CastsPerHour * rules.BuyLimitHours;
        var rows = (alchemy?.Items ?? [])
            .Where(item => item.BuyLimit > 0)
            .Select(item => (Item: item, Casts: Math.Min(item.BuyLimit!.Value, maximumCasts)))
            .Where(row => row.Item.DailyVolume >= row.Casts)
            .OrderByDescending(row => row.Item.ProfitPerCast * row.Casts)
            .Take(count)
            .ToList();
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
                    formatter.FormatPrice(alchemy!.RunePrice),
                    formatter.FormatDateTime(new DateTimeOffset(alchemy.CalculatedAtUtc))));
    }
}
