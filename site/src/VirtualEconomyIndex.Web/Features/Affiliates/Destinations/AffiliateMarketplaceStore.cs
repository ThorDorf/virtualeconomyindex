using Microsoft.EntityFrameworkCore;
using VirtualEconomyIndex.Data.Context;
using VirtualEconomyIndex.Domain.Catalogue;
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
        string? marketHashName = null;
        string? gameSlug = null;
        if (variantIdentifier is { } variant)
        {
            // Only a variant with a summary row gets a name: a marketplace may have no page for an item it never listed.
            var listing = await context.Set<MarketplaceListingSummary>()
                .AsNoTracking()
                .Where(summary => summary.VariantIdentifier == variant && summary.MarketplaceIdentifier == marketplace.Identifier)
                .Select(summary => new
                {
                    summary.ListingUrl,
                    MarketHashName = context.Set<ItemVariant>()
                        .Where(candidate => candidate.Identifier == summary.VariantIdentifier)
                        .Select(candidate => candidate.MarketHashName)
                        .FirstOrDefault(),
                    GameSlug = context.Set<ItemVariant>()
                        .Where(candidate => candidate.Identifier == summary.VariantIdentifier)
                        .Join(context.Set<Game>(), candidate => candidate.GameIdentifier, game => game.Identifier, (_, game) => game.Slug)
                        .FirstOrDefault(),
                })
                .SingleOrDefaultAsync(cancellationToken);
            listingUrl = listing?.ListingUrl;
            marketHashName = listing?.MarketHashName;
            gameSlug = listing?.GameSlug;
        }

        return new AffiliateMarketplaceRecord(marketplace.Identifier, marketplace.ConnectorName, marketplace.WebsiteUrl, listingUrl, marketHashName, gameSlug);
    }
}
