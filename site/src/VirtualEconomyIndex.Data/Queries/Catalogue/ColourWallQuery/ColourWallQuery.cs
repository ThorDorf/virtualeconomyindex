using Microsoft.EntityFrameworkCore;
using VirtualEconomyIndex.Data.Context;
using VirtualEconomyIndex.Domain.Catalogue;
using VirtualEconomyIndex.Domain.Pricing;
using VirtualEconomyIndex.Domain.Site;

namespace VirtualEconomyIndex.Data.Queries.Catalogue;

/// <summary>Reads a colour wall in at most 2 statements: the game (cached on its own, because the tags need its identifier) and the items.</summary>
internal sealed class ColourWallQuery(VirtualEconomyIndexDbContext context, ICachedQuery cachedQuery) : IColourWallQuery
{
    private const string CacheKeyPrefix = "ColourWall";
    private const string GameCacheKeyPrefix = "ColourWallGame";

    public async Task<IReadOnlyList<ColourWallItemReadModel>> GetAsync(string gameSlug, string categoryPath, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(gameSlug);
        ArgumentNullException.ThrowIfNull(categoryPath);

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
            $"{CacheKeyPrefix}:{gameSlug}:{categoryPath}",
            QueryCachePolicyNames.ItemList,
            [CacheTags.Prices(game.Identifier), CacheTags.Catalogue(game.Identifier)],
            token => ReadAsync(game.Identifier, categoryPath, token),
            cancellationToken) ?? [];
    }

    private async Task<IReadOnlyList<ColourWallItemReadModel>?> ReadAsync(short gameIdentifier, string categoryPath, CancellationToken cancellationToken)
    {
        var rows = await (
                from item in context.Set<Item>().AsNoTracking()
                join referencePrice in context.Set<ReferencePrice>().AsNoTracking()
                    on item.DefaultVariantIdentifier equals (int?)referencePrice.VariantIdentifier
                join page in context.Set<PageIndexState>().AsNoTracking()
                    on new { PageType = PageType.Item, EntityIdentifier = (int?)item.Identifier } equals new { page.PageType, page.EntityIdentifier }
                where item.GameIdentifier == gameIdentifier
                    && item.Category!.Path == categoryPath
                    && item.AttributesJson != null
                    && referencePrice.Price != null
                    && page.State != IndexState.Hidden
                orderby referencePrice.Price descending, item.Identifier
                select new { item.Name, page.UrlPath, item.AttributesJson, Price = referencePrice.Price!.Value })
            .ToListAsync(cancellationToken);

        return rows
            .Select(row => new ColourWallItemReadModel(
                row.Name,
                row.UrlPath,
                GameAttributeSerializer.Deserialize<ItemColourAttributes>(row.AttributesJson) ?? new ItemColourAttributes(),
                row.Price))
            .Where(item => item.Colour.ColourHex is not null)
            .ToList();
    }
}
