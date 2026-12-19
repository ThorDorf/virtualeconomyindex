namespace VirtualEconomyIndex.Web.Features.Affiliates.Links;

/// <summary>Where on the site an outbound marketplace link sits (plan section 5.2 rule 1). The name is the value of the <c>placement</c> query parameter.</summary>
public enum AffiliatePlacement
{
    /// <summary>Any value that is not one of the others; used by the redirect endpoint for an unrecognised query value.</summary>
    Unknown = 0,
    ComparisonTable,
    ItemSummary,
    MarketplaceProfile,
    FeaturedModule,
    Newsletter,
    Tool,
}
