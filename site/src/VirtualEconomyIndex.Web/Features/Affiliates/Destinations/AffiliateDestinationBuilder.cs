using System.Text.RegularExpressions;
using Microsoft.Extensions.Options;

namespace VirtualEconomyIndex.Web.Features.Affiliates.Destinations;

internal sealed partial class AffiliateDestinationBuilder(
    IAffiliateMarketplaceStore store,
    IOptions<AffiliateDestinationOptions> options,
    ILogger<AffiliateDestinationBuilder> logger) : IAffiliateDestinationBuilder
{
    private const string EncodedMarketHashNamePlaceholder = "{encodedMarketHashName}";
    private const string MarketHashNameSlugPlaceholder = "{marketHashNameSlug}";

    public async Task<AffiliateDestination?> BuildAsync(string marketplaceSlug, int? variantIdentifier, CancellationToken cancellationToken)
    {
        var record = await store.FindAsync(marketplaceSlug, variantIdentifier, cancellationToken);
        if (record is null)
        {
            return null;
        }

        options.Value.Marketplaces.TryGetValue(record.ConnectorName, out var configured);
        var websiteUrl = !string.IsNullOrWhiteSpace(configured?.WebsiteUrl) ? configured.WebsiteUrl : record.WebsiteUrl;
        var listingTemplate = configured?.GameListingUrlTemplates.GetValueOrDefault(record.GameSlug ?? string.Empty) ?? configured?.ListingUrlTemplate;
        var listingUrl = ApplyListingTemplate(listingTemplate, record.MarketHashName) ?? record.ListingUrl;
        var baseUrl = !string.IsNullOrWhiteSpace(listingUrl) ? listingUrl : websiteUrl;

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

    /// <summary>The address of the item's page at the marketplace, or <c>null</c> without a template or a usable name.</summary>
    internal static string? ApplyListingTemplate(string? template, string? marketHashName)
    {
        if (string.IsNullOrWhiteSpace(template) || string.IsNullOrWhiteSpace(marketHashName))
        {
            return null;
        }

        var slug = CreateMarketHashNameSlug(marketHashName);
        if (slug.Length == 0 && template.Contains(MarketHashNameSlugPlaceholder, StringComparison.Ordinal))
        {
            return null;
        }

        return template
            .Replace(EncodedMarketHashNamePlaceholder, Uri.EscapeDataString(marketHashName), StringComparison.Ordinal)
            .Replace(MarketHashNameSlugPlaceholder, slug, StringComparison.Ordinal);
    }

    /// <summary>
    /// The slug Waxpeer makes of a market hash name (checked 2026-12-22, see the connector's README): every run of characters outside a-z and 0-9 is one hyphen. It differs from the
    /// site's own slugs (URL-5), which write "&amp;" as "and" and drop apostrophes.
    /// </summary>
    internal static string CreateMarketHashNameSlug(string marketHashName)
    {
        return NonSlugCharacters().Replace(marketHashName.ToLowerInvariant(), "-").Trim('-');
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

    [GeneratedRegex("[^a-z0-9]+")]
    private static partial Regex NonSlugCharacters();

    [LoggerMessage(Level = LogLevel.Warning, Message = "The outbound destination of the marketplace {ConnectorName} was rejected: {Reason}.")]
    private static partial void LogRejected(ILogger logger, string connectorName, string reason);
}
