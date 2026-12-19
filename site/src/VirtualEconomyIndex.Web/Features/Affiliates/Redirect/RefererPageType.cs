namespace VirtualEconomyIndex.Web.Features.Affiliates.Redirect;

/// <summary>The page a click came from, derived from the same-origin <c>Referer</c> path. Stored by name in <c>affiliate_clicks.page_type</c>.</summary>
public enum RefererPageType
{
    Unknown,
    Item,
    Variant,
    Container,
    Collection,
    Marketplace,
    MarketplaceComparison,
    Tool,
}
