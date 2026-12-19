namespace VirtualEconomyIndex.Web.Features.Affiliates.Destinations;

/// <summary>The <c>Marketplaces</c> section as far as affiliates are concerned, keyed by connector name.</summary>
public sealed class AffiliateDestinationOptions
{
    public const string SectionName = "Marketplaces";

    /// <summary>The configuration path of the blocked advertiser domains (decision POS-5), read directly.</summary>
    public const string BlockedAdvertiserDomainsPath = "Advertising:BlockedAdvertiserDomains";

    public Dictionary<string, AffiliateMarketplaceOptions> Marketplaces { get; } = new(StringComparer.Ordinal);
}
