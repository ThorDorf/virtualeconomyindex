namespace VirtualEconomyIndex.Web.Features.Affiliates.Destinations;

/// <summary>
/// The affiliate keys of one <c>Marketplaces:&lt;ConnectorName&gt;</c> entry. The other keys of the entry (name, fees) belong to the
/// connector fragments and are ignored here. Placeholders of <see cref="AffiliateUrlTemplate"/>: <c>{listingUrl}</c>,
/// <c>{encodedListingUrl}</c>, <c>{websiteUrl}</c>.
/// </summary>
public sealed class AffiliateMarketplaceOptions
{
    public string Slug { get; set; } = string.Empty;

    public string WebsiteUrl { get; set; } = string.Empty;

    /// <summary>
    /// The address of one item's page at the marketplace, with or without an affiliate programme. Placeholders:
    /// <c>{encodedMarketHashName}</c> and <c>{marketHashNameSlug}</c>. When set, it replaces the stored listing URL of a variant the
    /// marketplace lists.
    /// </summary>
    public string ListingUrlTemplate { get; set; } = string.Empty;

    /// <summary>The template of a game whose item pages have another address, by game slug; the others use <see cref="ListingUrlTemplate"/>.</summary>
    public Dictionary<string, string> GameListingUrlTemplates { get; } = new(StringComparer.Ordinal);

    /// <summary>Plan section 5.2 rule 8: when false, the plain listing URL is used.</summary>
    public bool AffiliateEnabled { get; set; }

    public string AffiliateUrlTemplate { get; set; } = string.Empty;

    /// <summary>Hosts a destination may point to. Empty means the host of <see cref="WebsiteUrl"/>.</summary>
    public List<string> AffiliateAllowedHosts { get; set; } = [];
}
