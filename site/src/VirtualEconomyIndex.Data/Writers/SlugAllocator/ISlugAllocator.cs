using VirtualEconomyIndex.Domain.Slugs;
using VirtualEconomyIndex.Domain.UrlRedirects;

namespace VirtualEconomyIndex.Data.Writers;

/// <summary>
/// Issues unique, stable slugs per scope and renames them deliberately, leaving redirects (decision URL-5,
/// data model sections 2.4 and 4). Both methods join the caller's transaction and start one only when none is active.
/// They never write the entity's own <c>slug</c> column; the caller does that in the same transaction.
/// </summary>
public interface ISlugAllocator
{
    /// <summary>
    /// Allocates the slug of an entity. When the entity already has a current slug in the scope, that slug is returned
    /// unchanged. Otherwise the slug is generated from the display name and, when it exists in the scope (current or
    /// retired) or, in a root category scope, is reserved, the suffix <c>-2</c>, <c>-3</c>, … is tried until it is free.
    /// </summary>
    Task<Slug> AllocateAsync(
        string scopeKey,
        string displayName,
        string entityType,
        int entityIdentifier,
        CancellationToken cancellationToken);

    /// <summary>
    /// Allocates the slugs of several entities of one type in one scope with a bounded number of statements: the slugs
    /// are exactly those that <see cref="AllocateAsync"/> would return when called once per request in list order, so a
    /// collision gives the suffix to the later request. An entity that already has a current slug in the scope keeps it.
    /// </summary>
    /// <returns>The slug of every request, in the order of <paramref name="requests"/>.</returns>
    Task<IReadOnlyList<Slug>> AllocateManyAsync(
        string scopeKey,
        string entityType,
        IReadOnlyList<SlugRequest> requests,
        CancellationToken cancellationToken);

    /// <summary>
    /// Retires the current slug of an entity, allocates the slug of the new display name, writes one 301 row of
    /// <c>url_redirects</c> per rule (insert or update) and re-points existing redirects whose target is the
    /// <see cref="RedirectRule.FromPath"/> of a rule, so no chain is created.
    /// </summary>
    /// <returns>The new current slug. When the new display name generates the slug the entity already has, nothing changes and that slug is returned.</returns>
    /// <exception cref="InvalidOperationException">The entity has no current slug in the scope.</exception>
    /// <exception cref="ArgumentException">A rule has no target, or its target equals its source.</exception>
    Task<Slug> RenameAsync(
        string scopeKey,
        string entityType,
        int entityIdentifier,
        string newDisplayName,
        IReadOnlyList<RedirectRule> redirects,
        string reason,
        CancellationToken cancellationToken);
}
