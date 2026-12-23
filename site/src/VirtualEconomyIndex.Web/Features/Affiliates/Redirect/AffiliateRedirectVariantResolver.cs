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

        // Item slugs are unique per game (data model section 2.1). A link names its game in front of the slug, as in rust/crate-box;
        // one without a game means the site's first game that has the item.
        var separator = itemSlug.IndexOf('/', StringComparison.Ordinal);
        var gameSlug = separator < 0 ? null : itemSlug[..separator];
        var slug = itemSlug[(separator + 1)..];
        var itemIdentifiers = await context.Set<Item>()
            .AsNoTracking()
            .Where(item => item.Slug == slug)
            .Join(context.Set<Game>(), item => item.GameIdentifier, game => game.Identifier, (item, game) => new { item.Identifier, game.Slug, game.SortOrder })
            .Where(item => gameSlug == null || item.Slug == gameSlug)
            .OrderBy(item => item.SortOrder)
            .Select(item => item.Identifier)
            .Take(1)
            .ToListAsync(cancellationToken);
        if (itemIdentifiers.Count == 0)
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
