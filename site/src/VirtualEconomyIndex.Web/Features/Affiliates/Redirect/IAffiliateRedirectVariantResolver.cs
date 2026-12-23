namespace VirtualEconomyIndex.Web.Features.Affiliates.Redirect;

/// <summary>Finds the variant of a click from the item and variant slugs of the request.</summary>
public interface IAffiliateRedirectVariantResolver
{
    /// <summary>
    /// No item and no variant: found, without a variant. An item alone: found, without a variant. The item can carry its game, as in rust/crate-box; without one the site's first game that has it counts.
    /// An item and a variant: the variant of that item with that slug. A variant without an item, or anything unknown: not found.
    /// </summary>
    Task<AffiliateRedirectVariant> ResolveAsync(string? itemSlug, string? variantSlug, CancellationToken cancellationToken);
}
