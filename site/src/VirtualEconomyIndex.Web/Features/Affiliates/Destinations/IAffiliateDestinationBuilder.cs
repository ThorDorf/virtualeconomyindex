namespace VirtualEconomyIndex.Web.Features.Affiliates.Destinations;

/// <summary>
/// Turns a marketplace, and optionally a variant, into the outbound destination (plan section 5.2 rules 2 and 8). The result is built only
/// from stored data and configuration, never from a URL in the request.
/// </summary>
public interface IAffiliateDestinationBuilder
{
    /// <summary>The destination, or <c>null</c> for an unknown or not displayed marketplace or a result that fails the scheme and host check.</summary>
    Task<AffiliateDestination?> BuildAsync(string marketplaceSlug, int? variantIdentifier, CancellationToken cancellationToken);
}
