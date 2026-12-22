using VirtualEconomyIndex.Data.Queries.Catalogue;
using VirtualEconomyIndex.Web.Features.Content.ShortCodes;

namespace VirtualEconomyIndex.Web.Features.Content.TableShortCodes;

/// <summary><c>{{table:variant-prices:item}}</c>: the price of every variant of an item; a variant without a price has a dash.</summary>
public sealed class VariantPricesTableSource(IItemPageQuery itemPageQuery, TableBlockFactory table) : ITableShortCodeSource
{
    public string Key => "variant-prices";

    public async ValueTask<TableBlockViewModel?> BuildAsync(IReadOnlyList<string> arguments, ShortCodeContext context, CancellationToken cancellationToken)
    {
        if (arguments.Count != 1 || string.IsNullOrWhiteSpace(arguments[0]))
        {
            return null;
        }

        var item = await itemPageQuery.GetAsync(table.GameSlug(context), arguments[0], cancellationToken);
        if (item is null || item.Variants.All(variant => variant.ReferencePrice is null))
        {
            return null;
        }

        var variants = item.Variants.Take(table.Options.MaximumRowCount).ToList();
        return new TableBlockViewModel(
            table.Text("VariantPricesCaption", item.Item.Name),
            [
                table.TextColumn("Variant"),
                table.NumberColumn("ReferencePrice"),
                table.NumberColumn("LowestPrice"),
                table.NumberColumn("MarketplaceCount", priority: 2),
            ],
            [.. variants.Select(variant => TableBlockFactory.Row(
                table.IsStale(variant.ReferencePrice),
                ("Variant", table.Plain(variant.Label)),
                ("ReferencePrice", table.Money(variant.ReferencePrice)),
                ("LowestPrice", table.Money(variant.LowestPrice)),
                ("MarketplaceCount", table.Count(variant.MarketplaceCount))))],
            table.SourceNote("ReferencePriceSource", variants.Select(variant => variant.ReferencePrice?.ObservedAtUtc)));
    }
}
