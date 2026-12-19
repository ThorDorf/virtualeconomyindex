using Microsoft.EntityFrameworkCore;
using VirtualEconomyIndex.Data.Context;
using VirtualEconomyIndex.Domain.Pricing;

namespace VirtualEconomyIndex.Web.Features.Affiliates.Destinations;

internal sealed class AffiliateMarketplaceStore(VirtualEconomyIndexDbContext context) : IAffiliateMarketplaceStore
{
    public async Task<AffiliateMarketplaceRecord?> FindAsync(string marketplaceSlug, int? variantIdentifier, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(marketplaceSlug))
        {
            return null;
        }

        var marketplace = await context.Set<Marketplace>()
            .AsNoTracking()
            .Where(candidate => candidate.Slug == marketplaceSlug && candidate.IsDisplayed)
            .Select(candidate => new { candidate.Identifier, candidate.ConnectorName, candidate.WebsiteUrl })
            .SingleOrDefaultAsync(cancellationToken);
        if (marketplace is null)
        {
            return null;
        }

        string? listingUrl = null;
        if (variantIdentifier is { } variant)
        {
            listingUrl = await context.Set<MarketplaceListingSummary>()
                .AsNoTracking()
                .Where(summary => summary.VariantIdentifier == variant && summary.MarketplaceIdentifier == marketplace.Identifier)
                .Select(summary => summary.ListingUrl)
                .SingleOrDefaultAsync(cancellationToken);
        }

        return new AffiliateMarketplaceRecord(marketplace.Identifier, marketplace.ConnectorName, marketplace.WebsiteUrl, listingUrl);
    }
}
