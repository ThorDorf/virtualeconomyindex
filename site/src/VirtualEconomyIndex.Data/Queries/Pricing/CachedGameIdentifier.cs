#pragma warning disable IDE0130 // The namespace is the project name plus the area folder (conventions of workstream DAT).
using Microsoft.EntityFrameworkCore;
using VirtualEconomyIndex.Data.Context;
using VirtualEconomyIndex.Domain.Catalogue;

namespace VirtualEconomyIndex.Data.Queries.Pricing;

/// <summary>The identifier of a game by its slug, cached on its own because the cache tags of a result need it first.</summary>
internal sealed record CachedGameIdentifier(short Value)
{
    private const string CacheKeyPrefix = "GameIdentifier";

    public static Task<CachedGameIdentifier?> ReadAsync(
        VirtualEconomyIndexDbContext context,
        ICachedQuery cachedQuery,
        string gameSlug,
        CancellationToken cancellationToken) => cachedQuery.GetOrCreateAsync(
            $"{CacheKeyPrefix}:{gameSlug}",
            QueryCachePolicyNames.ItemList,
            [],
            token => context.Set<Game>()
                .AsNoTracking()
                .Where(game => game.Slug == gameSlug)
                .Select(game => new CachedGameIdentifier(game.Identifier))
                .FirstOrDefaultAsync(token),
            cancellationToken);
}
