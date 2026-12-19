namespace VirtualEconomyIndex.Web.Features.Affiliates.Redirect;

/// <summary>Where an outbound link was placed (plan section 5.2 rule 1). Stored by name in <c>affiliate_clicks.placement</c>.</summary>
public enum AffiliatePlacement
{
    Unknown,
    ComparisonTable,
    ItemSummary,
    MarketplaceProfile,
    FeaturedModule,
    Newsletter,
    Tool,
}
