using Microsoft.EntityFrameworkCore;
using VirtualEconomyIndex.Data.Context;
using VirtualEconomyIndex.Domain.Catalogue;
using VirtualEconomyIndex.Domain.Pricing;
using VirtualEconomyIndex.Domain.Site;

namespace VirtualEconomyIndex.Data.Queries.Catalogue;

/// <summary>Reads the items of some kinds in 2 statements: the game, then its priced items; the kind is compared here, because the provider translates no JSON column.</summary>
internal sealed class ItemKindQuery(VirtualEconomyIndexDbContext context, ICachedQuery cachedQuery) : IItemKindQuery
{
    private const string CacheKeyPrefix = "ItemKind";
    private const string GameCacheKeyPrefix = "ItemKindGame";

    public async Task<IReadOnlyList<ItemKindReadModel>> GetAsync(string gameSlug, IReadOnlyList<string> kinds, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(gameSlug);
        ArgumentNullException.ThrowIfNull(kinds);

        var game = await cachedQuery.GetOrCreateAsync(
            $"{GameCacheKeyPrefix}:{gameSlug}",
            QueryCachePolicyNames.ItemList,
            [],
            token => context.Set<Game>()
                .AsNoTracking()
                .Where(candidate => candidate.Slug == gameSlug)
                .Select(candidate => new ItemListGameReadModel(candidate.Identifier, candidate.Slug, candidate.Name, candidate.ShortName))
                .FirstOrDefaultAsync(token),
            cancellationToken);
        if (game is null)
        {
            return [];
        }

        return await cachedQuery.GetOrCreateAsync(
            $"{CacheKeyPrefix}:{gameSlug}:{string.Join('|', kinds)}",
            QueryCachePolicyNames.ItemList,
            [CacheTags.Prices(game.Identifier), CacheTags.Catalogue(game.Identifier)],
            token => ReadAsync(game.Identifier, kinds.ToHashSet(StringComparer.Ordinal), token),
            cancellationToken) ?? [];
    }

    private async Task<IReadOnlyList<ItemKindReadModel>?> ReadAsync(short gameIdentifier, HashSet<string> kinds, CancellationToken cancellationToken)
    {
        var rows = await (
                from item in context.Set<Item>().AsNoTracking()
                join referencePrice in context.Set<ReferencePrice>().AsNoTracking()
                    on item.DefaultVariantIdentifier equals (int?)referencePrice.VariantIdentifier
                join page in context.Set<PageIndexState>().AsNoTracking()
                    on item.Identifier equals page.EntityIdentifier
                where item.GameIdentifier == gameIdentifier
                    && item.AttributesJson != null
                    && item.ImageSourceUrl != null
                    && page.PageType == PageType.Item
                    && page.State != IndexState.Hidden
                    && referencePrice.Price > 0
                    && referencePrice.ListedValue > 0
                orderby referencePrice.ListedValue descending, item.Identifier
                select new { item.Name, page.UrlPath, item.ImageSourceUrl, item.AttributesJson, Price = referencePrice.Price!.Value, referencePrice.ListedValue })
            .ToListAsync(cancellationToken);

        return rows
            .Select(row => new ItemKindReadModel(
                row.Name,
                row.UrlPath,
                row.ImageSourceUrl!,
                GameAttributeSerializer.Deserialize<SteamGameItem>(row.AttributesJson)?.Kind ?? string.Empty,
                row.Price,
                row.ListedValue))
            .Where(item => kinds.Contains(item.Kind))
            .ToList();
    }
}
