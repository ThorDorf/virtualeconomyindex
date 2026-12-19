using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Web.Features.Affiliates.Destinations;

namespace VirtualEconomyIndex.Web.Features.Affiliates.Disclosure;

/// <summary>
/// Reads the <c>Marketplaces</c> configuration section: an entry is listed when <c>AffiliateEnabled</c> is true. The display name is the
/// <c>Name</c> key of the entry (the connector name when absent).
/// </summary>
internal sealed class PayingMarketplaceListProvider(
    IOptions<AffiliateDestinationOptions> options,
    IConfiguration configuration,
    IEnumerable<IFeaturedPartnerSource> featuredPartnerSources) : IPayingMarketplaceListProvider
{
    public IReadOnlyList<PayingMarketplace> Get()
    {
        return options.Value.Marketplaces
            .Where(entry => entry.Value.AffiliateEnabled && !string.IsNullOrWhiteSpace(entry.Value.Slug))
            .Select(entry => new PayingMarketplace(
                Name: configuration[$"{AffiliateDestinationOptions.SectionName}:{entry.Key}:Name"] ?? entry.Key,
                Slug: entry.Value.Slug,
                IsFeaturedPartner: featuredPartnerSources.Any(source => source.IsFeaturedPartner(entry.Value.Slug))))
            .OrderBy(marketplace => marketplace.Name, StringComparer.OrdinalIgnoreCase)
            .ThenBy(marketplace => marketplace.Slug, StringComparer.Ordinal)
            .ToList();
    }
}
