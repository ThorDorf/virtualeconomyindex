namespace VirtualEconomyIndex.Web.Features.Affiliates.Destinations;

/// <summary>The stored facts the builder needs: a displayed marketplace row and, for a variant the marketplace lists, its listing URL and market hash name.</summary>
public sealed record AffiliateMarketplaceRecord(short MarketplaceIdentifier, string ConnectorName, string WebsiteUrl, string? ListingUrl, string? MarketHashName = null);
