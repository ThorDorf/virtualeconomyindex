using VirtualEconomyIndex.Data.Queries.Marketplaces;
using VirtualEconomyIndex.Web.Features.Affiliates.Links;
using VirtualEconomyIndex.Web.Features.Affiliates.Redirect;
using VirtualEconomyIndex.Web.Features.Content.InlineShortCodes;
using VirtualEconomyIndex.Web.Features.Content.ShortCodes;

namespace VirtualEconomyIndex.Web.Features.Content.TableShortCodes;

/// <summary>
/// <c>{{table:data-sources}}</c>: what the site takes from each displayed marketplace (compliance document section 10.6), from
/// configuration. A displayed marketplace without a configured description is left out.
/// </summary>
public sealed class DataSourcesTableSource(
    IMarketplaceListQuery marketplaceListQuery,
    IOutboundMarketplaceLinkBuilder linkBuilder,
    InlineValueHtml values,
    TableBlockFactory table) : ITableShortCodeSource
{
    public string Key => "data-sources";

    public async ValueTask<TableBlockViewModel?> BuildAsync(IReadOnlyList<string> arguments, ShortCodeContext context, CancellationToken cancellationToken)
    {
        if (arguments.Count != 0)
        {
            return null;
        }

        var descriptions = table.Options.DataSources;
        var marketplaces = (await marketplaceListQuery.GetAsync(cancellationToken)).Marketplaces
            .Where(marketplace => descriptions.ContainsKey(marketplace.ConnectorName))
            .Take(table.Options.MaximumRowCount)
            .ToList();
        return new TableBlockViewModel(
            table.Text("DataSourcesCaption"),
            [
                table.TextColumn("Source"),
                table.TextColumn("Taken"),
                table.TextColumn("Frequency", priority: 2),
                table.TextColumn("Attribution", priority: 3),
                table.TextColumn("TermsReadOn", priority: 3),
            ],
            [.. marketplaces.Select(marketplace =>
            {
                var description = descriptions[marketplace.ConnectorName];
                var link = linkBuilder.Build(marketplace.Slug, null, null, AffiliatePlacement.ItemSummary);
                return TableBlockFactory.Row(
                    false,
                    ("Source", values.MarketplaceLink(marketplace.Name, link)),
                    ("Taken", table.Plain(description.Taken)),
                    ("Frequency", table.Plain(description.Frequency)),
                    ("Attribution", table.Plain(description.Attribution)),
                    ("TermsReadOn", table.Date(description.TermsReadOn)));
            })],
            table.SourceNote("DataSourcesSource", marketplaces.Select(marketplace => marketplace.LastSeenAtUtc)));
    }
}
