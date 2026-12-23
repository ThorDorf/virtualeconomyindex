using VirtualEconomyIndex.Data.Queries.Pricing;
using VirtualEconomyIndex.Web.Features.Affiliates.Links;
using VirtualEconomyIndex.Web.Features.Content.InlineShortCodes;

namespace VirtualEconomyIndex.Web.Features.Content.TableShortCodes;

/// <summary><c>{{table:cheapest:category|all:count}}</c>: the items with the lowest reference price, and where the lowest price is asked.</summary>
public sealed class CheapestTableSource(
    IPriceRankingQuery query,
    IOutboundMarketplaceLinkBuilder linkBuilder,
    InlineValueHtml values,
    TableBlockFactory table) : PriceRankingTableSource(PriceRankingDirection.Cheapest, query, linkBuilder, values, table)
{
    public override string Key => "cheapest";
}
