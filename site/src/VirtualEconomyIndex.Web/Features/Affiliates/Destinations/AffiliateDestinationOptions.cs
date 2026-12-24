namespace VirtualEconomyIndex.Web.Features.Affiliates.Destinations;

/// <summary>The <c>Marketplaces</c> section as far as affiliates are concerned, keyed by connector name.</summary>
public sealed class AffiliateDestinationOptions
{
    public const string SectionName = "Marketplaces";

    /// <summary>The configuration path of the blocked advertiser domains (decision POS-5), read directly.</summary>
    public const string BlockedAdvertiserDomainsPath = "Advertising:BlockedAdvertiserDomains";

    internal static List<string> ReadBlockedAdvertiserDomains(IConfiguration configuration) =>
        (configuration.GetSection(BlockedAdvertiserDomainsPath).Get<Dictionary<string, bool>>() ?? [])
            .Where(domain => domain.Value)
            .Select(domain => domain.Key.Trim().TrimStart('.'))
            .ToList();

    public Dictionary<string, AffiliateMarketplaceOptions> Marketplaces { get; } = new(StringComparer.Ordinal);
}
