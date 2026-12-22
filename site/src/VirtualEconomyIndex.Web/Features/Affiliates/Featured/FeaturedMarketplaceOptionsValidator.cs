using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Web.Features.Affiliates.Destinations;

namespace VirtualEconomyIndex.Web.Features.Affiliates.Featured;

/// <summary>At most three known partners, each with its copy and dates, and none on a blocked advertiser domain (decision POS-5).</summary>
internal sealed class FeaturedMarketplaceOptionsValidator(
    IConfiguration configuration,
    IOptions<AffiliateDestinationOptions> destinationOptions,
    IStringLocalizer<FeaturedMarketplace> localizer) : IValidateOptions<FeaturedMarketplaceOptions>
{
    public ValidateOptionsResult Validate(string? name, FeaturedMarketplaceOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);

        const string Path = FeaturedMarketplaceOptions.SectionName + ":Partners";
        var failures = new List<string>();
        if (options.Partners.Count > FeaturedMarketplaceOptions.MaximumPartners)
        {
            failures.Add($"{Path} has {options.Partners.Count} entries; at most {FeaturedMarketplaceOptions.MaximumPartners} are allowed.");
        }

        if (options.Partners.DistinctBy(partner => partner.MarketplaceSlug, StringComparer.Ordinal).Count() != options.Partners.Count)
        {
            failures.Add($"{Path} names a marketplace twice, which would give it a larger share.");
        }

        var blockedDomains = (configuration.GetSection(AffiliateDestinationOptions.BlockedAdvertiserDomainsPath).Get<string[]>() ?? [])
            .Where(domain => !string.IsNullOrWhiteSpace(domain))
            .Select(domain => domain.Trim().TrimStart('.'))
            .ToList();
        foreach (var partner in options.Partners)
        {
            var slug = partner.MarketplaceSlug;
            var marketplace = destinationOptions.Value.Marketplaces.Values
                .FirstOrDefault(candidate => slug.Length > 0 && string.Equals(candidate.Slug, slug, StringComparison.Ordinal));
            if (marketplace is null)
            {
                failures.Add($"{Path}: no configured marketplace has the slug '{slug}'.");
            }
            else if (Hosts(marketplace).Any(host => blockedDomains.Any(domain => IsWithin(host, domain))))
            {
                failures.Add($"{Path}: '{slug}' is listed in {AffiliateDestinationOptions.BlockedAdvertiserDomainsPath}.");
            }

            if (string.IsNullOrWhiteSpace(partner.CopyResourceKey) || localizer[partner.CopyResourceKey].ResourceNotFound)
            {
                failures.Add($"{Path}: the CopyResourceKey '{partner.CopyResourceKey}' of '{slug}' has no text.");
            }

            if (partner.StartsOn == default || partner.EndsOn < partner.StartsOn)
            {
                failures.Add($"{Path}: '{slug}' needs a StartsOn and an EndsOn that is not before it.");
            }
        }

        return failures.Count == 0 ? ValidateOptionsResult.Success : ValidateOptionsResult.Fail(failures);
    }

    private static IEnumerable<string> Hosts(AffiliateMarketplaceOptions marketplace)
    {
        return Uri.TryCreate(marketplace.WebsiteUrl, UriKind.Absolute, out var website)
            ? marketplace.AffiliateAllowedHosts.Append(website.Host)
            : marketplace.AffiliateAllowedHosts;
    }

    private static bool IsWithin(string host, string domain)
    {
        return host.Equals(domain, StringComparison.OrdinalIgnoreCase) || host.EndsWith("." + domain, StringComparison.OrdinalIgnoreCase);
    }
}
