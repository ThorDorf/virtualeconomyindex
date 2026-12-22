using VirtualEconomyIndex.Data.Queries.Indexes;
using VirtualEconomyIndex.Web.Features.Content.ShortCodes;
using VirtualEconomyIndex.Web.Pages.Items.Item;

namespace VirtualEconomyIndex.Web.Features.Content.TableShortCodes;

/// <summary><c>{{table:index-constituents:index:count}}</c>: the largest current constituents of a live index.</summary>
public sealed class IndexConstituentsTableSource(IIndexPageQuery indexPageQuery, TableBlockFactory table) : ITableShortCodeSource
{
    public string Key => "index-constituents";

    public async ValueTask<TableBlockViewModel?> BuildAsync(IReadOnlyList<string> arguments, ShortCodeContext context, CancellationToken cancellationToken)
    {
        if (arguments.Count != 2 || !table.TryParseCount(arguments[1], out var count))
        {
            return null;
        }

        var index = await indexPageQuery.GetAsync(arguments[0], cancellationToken);
        if (index is null)
        {
            return null;
        }

        var gameSlug = index.Index.GameSlug ?? table.GameSlug(context);
        var constituents = index.Constituents.Take(count).ToList();
        return new TableBlockViewModel(
            table.Text("IndexConstituentsCaption", index.Index.Name),
            [
                table.TextColumn("Item"),
                table.NumberColumn("Weight"),
                table.NumberColumn("ReferencePrice"),
                table.NumberColumn("Change24Hours", priority: 2),
            ],
            [.. constituents.Select(constituent => TableBlockFactory.Row(
                table.IsStale(constituent.ReferencePrice),
                ("Item", table.Link(table.Text("ItemWithVariant", constituent.ItemName, constituent.VariantLabel), ItemPageBodyBuilder.ItemPath(gameSlug, constituent.ItemSlug))),
                ("Weight", table.Ratio(constituent.Weight)),
                ("ReferencePrice", table.Money(constituent.ReferencePrice)),
                ("Change24Hours", table.Change(constituent.ChangePercent24Hours))))],
            table.SourceNote("ReferencePriceSource", constituents.Select(constituent => constituent.ReferencePrice?.ObservedAtUtc)));
    }
}
