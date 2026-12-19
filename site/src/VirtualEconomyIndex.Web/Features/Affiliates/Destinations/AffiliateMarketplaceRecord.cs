namespace VirtualEconomyIndex.Web.Features.Affiliates.Destinations;

/// <summary>The stored facts the builder needs: a displayed marketplace row and the variant's listing URL when there is one.</summary>
public sealed record AffiliateMarketplaceRecord(short MarketplaceIdentifier, string ConnectorName, string WebsiteUrl, string? ListingUrl);
