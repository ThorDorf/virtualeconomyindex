using VirtualEconomyIndex.Data.Queries.Pricing;
using VirtualEconomyIndex.Web.Features.Affiliates.Links;
using VirtualEconomyIndex.Web.Features.Content.InlineShortCodes;

namespace VirtualEconomyIndex.Web.Features.Content.TableShortCodes;

/// <summary>
/// <c>{{table:most-expensive-named:name-part:count}}</c>: the items with this in their name, such as <c>Charizard</c>, the
/// highest reference price first.
/// </summary>
public sealed class MostExpensiveNamedTableSource(
    IPriceRankingQuery query,
    IOutboundMarketplaceLinkBuilder linkBuilder,
    InlineValueHtml values,
    TableBlockFactory table) : PriceRankingTableSource(PriceRankingDirection.MostExpensive, query, linkBuilder, values, table)
{
    public override string Key => "most-expensive-named";

    protected override bool RanksByName => true;
}
