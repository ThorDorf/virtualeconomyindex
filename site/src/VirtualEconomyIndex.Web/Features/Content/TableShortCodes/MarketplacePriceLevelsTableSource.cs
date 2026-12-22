using VirtualEconomyIndex.Data.Queries.Marketplaces;
using VirtualEconomyIndex.Web.Features.Content.ShortCodes;

namespace VirtualEconomyIndex.Web.Features.Content.TableShortCodes;

/// <summary><c>{{table:marketplace-price-levels}}</c>: how many items each marketplace prices and how often it holds the lowest ask.</summary>
public sealed class MarketplacePriceLevelsTableSource(IMarketplaceListQuery marketplaceListQuery, TableBlockFactory table) : ITableShortCodeSource
{
    public string Key => "marketplace-price-levels";

    public async ValueTask<TableBlockViewModel?> BuildAsync(IReadOnlyList<string> arguments, ShortCodeContext context, CancellationToken cancellationToken)
    {
        if (arguments.Count != 0)
        {
            return null;
        }

        var marketplaces = (await marketplaceListQuery.GetAsync(cancellationToken)).Marketplaces
            .Where(marketplace => marketplace.ItemCoverage > 0)
            .Take(table.Options.MaximumRowCount)
            .ToList();
        return new TableBlockViewModel(
            table.Text("MarketplacePriceLevelsCaption"),
            [
                table.TextColumn("Marketplace"),
                table.NumberColumn("ItemsPriced"),
                table.NumberColumn("CheapestCount", priority: 2),
                table.NumberColumn("CheapestShare"),
            ],
            [.. marketplaces.Select(marketplace => TableBlockFactory.Row(
                false,
                ("Marketplace", table.Plain(marketplace.Name)),
                ("ItemsPriced", table.Count(marketplace.ItemCoverage)),
                ("CheapestCount", table.Count(marketplace.CheapestCount)),
                ("CheapestShare", table.Ratio(marketplace.CheapestShare))))],
            table.SourceNote("MarketplacePriceLevelsSource", marketplaces.Select(marketplace => marketplace.LastSeenAtUtc)));
    }
}
