using VirtualEconomyIndex.Data.Queries.Content;
using VirtualEconomyIndex.Web.Features.Content.ShortCodes;
using VirtualEconomyIndex.Web.Pages.Items.Item;

namespace VirtualEconomyIndex.Web.Features.Content.TableShortCodes;

/// <summary><c>{{table:since-update:update-slug:count}}</c>: the largest price changes since a game update, in either direction.</summary>
public sealed class SinceUpdateTableSource(IUpdatePageQuery updatePageQuery, TableBlockFactory table) : ITableShortCodeSource
{
    public string Key => "since-update";

    public async ValueTask<TableBlockViewModel?> BuildAsync(IReadOnlyList<string> arguments, ShortCodeContext context, CancellationToken cancellationToken)
    {
        if (arguments.Count != 2 || arguments[0].Length == 0 || !table.TryParseCount(arguments[1], out var count))
        {
            return null;
        }

        var update = await updatePageQuery.GetAsync(table.GameSlug(context), arguments[0], cancellationToken);
        return update is null ? null : Build(update, count);
    }

    /// <summary>The table for an update that is already read; without rows when nothing moved.</summary>
    public TableBlockViewModel Build(UpdatePageReadModel update, int count)
    {
        ArgumentNullException.ThrowIfNull(update);

        var movers = update.GainersSinceUpdate.Concat(update.LosersSinceUpdate)
            .OrderByDescending(mover => Math.Abs(mover.ChangePercent))
            .Take(count)
            .ToList();
        return new TableBlockViewModel(
            table.Text("SinceUpdateCaption"),
            [
                table.TextColumn("Item"),
                table.NumberColumn("PriceBefore", priority: 2),
                table.NumberColumn("ReferencePrice"),
                table.NumberColumn("Change"),
            ],
            [.. movers.Select(mover => TableBlockFactory.Row(
                table.IsStale(mover.CurrentReferencePrice),
                ("Item", table.Link(table.Text("ItemWithVariant", mover.ItemName, mover.VariantLabel), mover.UrlPath is null ? null : ItemPageBodyBuilder.VersionPath(mover.UrlPath, mover.VariantLabel, mover.VariantSlug))),
                ("PriceBefore", table.Money(mover.PriceOnUpdateDate)),
                ("ReferencePrice", table.Money(mover.CurrentReferencePrice)),
                ("Change", table.Change(mover.ChangePercent))))],
            table.SourceNote("ReferencePriceSource", movers.Select(mover => (DateTime?)mover.CurrentReferencePrice.ObservedAtUtc)));
    }
}
