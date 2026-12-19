using Microsoft.EntityFrameworkCore;
using VirtualEconomyIndex.Data.Context;
using VirtualEconomyIndex.Domain.Catalogue;

namespace VirtualEconomyIndex.Web.Features.Affiliates.Redirect;

internal sealed class AffiliateRedirectVariantResolver(VirtualEconomyIndexDbContext context) : IAffiliateRedirectVariantResolver
{
    public async Task<AffiliateRedirectVariant> ResolveAsync(string? itemSlug, string? variantSlug, CancellationToken cancellationToken)
    {
        if (string.IsNullOrEmpty(itemSlug))
        {
            return string.IsNullOrEmpty(variantSlug) ? AffiliateRedirectVariant.NoVariant : AffiliateRedirectVariant.NotFound;
        }

        // Item slugs are unique per game (data model section 2.1) and the URL carries no game: two matches cannot be told apart.
        var itemIdentifiers = await context.Set<Item>()
            .AsNoTracking()
            .Where(item => item.Slug == itemSlug)
            .Select(item => item.Identifier)
            .Take(2)
            .ToListAsync(cancellationToken);
        if (itemIdentifiers.Count != 1)
        {
            return AffiliateRedirectVariant.NotFound;
        }

        if (string.IsNullOrEmpty(variantSlug))
        {
            return AffiliateRedirectVariant.NoVariant;
        }

        var itemIdentifier = itemIdentifiers[0];
        var variantIdentifiers = await context.Set<ItemVariant>()
            .AsNoTracking()
            .Where(variant => variant.ItemIdentifier == itemIdentifier && variant.Slug == variantSlug)
            .Select(variant => variant.Identifier)
            .Take(1)
            .ToListAsync(cancellationToken);
        return variantIdentifiers.Count == 1 ? new AffiliateRedirectVariant(true, variantIdentifiers[0]) : AffiliateRedirectVariant.NotFound;
    }
}
