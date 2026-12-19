namespace VirtualEconomyIndex.Web.Features.Affiliates.Destinations;

/// <summary>The outbound destination of one marketplace; <see cref="IsAffiliateLink"/> is true when an affiliate template produced <see cref="Url"/>.</summary>
public sealed record AffiliateDestination(short MarketplaceIdentifier, Uri Url, bool IsAffiliateLink);
