using VirtualEconomyIndex.Data.Queries.Pricing;
using VirtualEconomyIndex.Web.Features.Affiliates.Links;
using VirtualEconomyIndex.Web.Features.Content.InlineShortCodes;

namespace VirtualEconomyIndex.Web.Features.Content.TableShortCodes;

/// <summary><c>{{table:most-expensive:category|all:count}}</c>: the items with the highest reference price.</summary>
public sealed class MostExpensiveTableSource(
    IPriceRankingQuery query,
    IOutboundMarketplaceLinkBuilder linkBuilder,
    InlineValueHtml values,
    TableBlockFactory table) : PriceRankingTableSource(PriceRankingDirection.MostExpensive, query, linkBuilder, values, table)
{
    public override string Key => "most-expensive";
}
