using Microsoft.Extensions.Options;

namespace VirtualEconomyIndex.Web.Features.Affiliates.Destinations;

internal sealed partial class AffiliateDestinationBuilder(
    IAffiliateMarketplaceStore store,
    IOptions<AffiliateDestinationOptions> options,
    ILogger<AffiliateDestinationBuilder> logger) : IAffiliateDestinationBuilder
{
    public async Task<AffiliateDestination?> BuildAsync(string marketplaceSlug, int? variantIdentifier, CancellationToken cancellationToken)
    {
        var record = await store.FindAsync(marketplaceSlug, variantIdentifier, cancellationToken);
        if (record is null)
        {
            return null;
        }

        options.Value.Marketplaces.TryGetValue(record.ConnectorName, out var configured);
        var websiteUrl = !string.IsNullOrWhiteSpace(configured?.WebsiteUrl) ? configured.WebsiteUrl : record.WebsiteUrl;
        var baseUrl = !string.IsNullOrWhiteSpace(record.ListingUrl) ? record.ListingUrl : websiteUrl;

        var isAffiliateLink = configured is { AffiliateEnabled: true } && !string.IsNullOrWhiteSpace(configured.AffiliateUrlTemplate);
        var candidate = isAffiliateLink
            ? ApplyTemplate(configured!.AffiliateUrlTemplate, baseUrl, websiteUrl)
            : baseUrl;

        if (!Uri.TryCreate(candidate, UriKind.Absolute, out var url) || url.Scheme != Uri.UriSchemeHttps)
        {
            LogRejected(logger, record.ConnectorName, "the destination is not an absolute https URL");
            return null;
        }

        if (!IsAllowedHost(url.Host, configured, websiteUrl))
        {
            LogRejected(logger, record.ConnectorName, $"the host {url.Host} is not allowed");
            return null;
        }

        return new AffiliateDestination(record.MarketplaceIdentifier, url, isAffiliateLink);
    }

    internal static string ApplyTemplate(string template, string listingUrl, string websiteUrl)
    {
        return template
            .Replace("{encodedListingUrl}", Uri.EscapeDataString(listingUrl), StringComparison.Ordinal)
            .Replace("{listingUrl}", listingUrl, StringComparison.Ordinal)
            .Replace("{websiteUrl}", websiteUrl, StringComparison.Ordinal);
    }

    internal static IReadOnlyList<string> AllowedHosts(AffiliateMarketplaceOptions? configured, string websiteUrl)
    {
        if (configured is { AffiliateAllowedHosts.Count: > 0 })
        {
            return configured.AffiliateAllowedHosts;
        }

        return Uri.TryCreate(websiteUrl, UriKind.Absolute, out var website) ? [website.Host] : [];
    }

    private static bool IsAllowedHost(string host, AffiliateMarketplaceOptions? configured, string websiteUrl)
    {
        return AllowedHosts(configured, websiteUrl).Any(allowed => string.Equals(allowed?.Trim(), host, StringComparison.OrdinalIgnoreCase));
    }

    [LoggerMessage(Level = LogLevel.Warning, Message = "The outbound destination of the marketplace {ConnectorName} was rejected: {Reason}.")]
    private static partial void LogRejected(ILogger logger, string connectorName, string reason);
}
