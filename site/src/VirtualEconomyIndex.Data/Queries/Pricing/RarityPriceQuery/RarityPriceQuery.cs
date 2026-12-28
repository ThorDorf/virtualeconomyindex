#pragma warning disable IDE0130 // The namespace is the project name plus the area folder (conventions of workstream DAT).
using Microsoft.EntityFrameworkCore;
using VirtualEconomyIndex.Data.Context;
using VirtualEconomyIndex.Domain.Catalogue;
using VirtualEconomyIndex.Domain.Pricing;
using VirtualEconomyIndex.Domain.Site;

namespace VirtualEconomyIndex.Data.Queries.Pricing;

/// <summary>Three statements when uncached: the game, the prices of its variants and the addresses of the item pages.</summary>
internal sealed class RarityPriceQuery(VirtualEconomyIndexDbContext context, ICachedQuery cachedQuery) : IRarityPriceQuery
{
    private const string CacheKeyPrefix = "RarityPrices";

    public async Task<IReadOnlyList<RarityPriceReadModel>> GetAsync(string gameSlug, IReadOnlyList<string> rarityKeys, string wearSlug, CancellationToken cancellationToken)
    {
        ArgumentException.ThrowIfNullOrEmpty(gameSlug);
        ArgumentNullException.ThrowIfNull(rarityKeys);
        ArgumentException.ThrowIfNullOrEmpty(wearSlug);

        var gameIdentifier = await CachedGameIdentifier.ReadAsync(context, cachedQuery, gameSlug, cancellationToken);

        return gameIdentifier is not { Value: var identifier }
            ? []
            : await cachedQuery.GetOrCreateAsync<IReadOnlyList<RarityPriceReadModel>>(
                $"{CacheKeyPrefix}:{gameSlug}:{wearSlug}:{string.Join(',', rarityKeys)}",
                QueryCachePolicyNames.ItemList,
                [CacheTags.Prices(identifier), CacheTags.Catalogue(identifier)],
                async token => await ReadAsync(identifier, rarityKeys, wearSlug, token),
                cancellationToken) ?? [];
    }

    private async Task<List<RarityPriceReadModel>> ReadAsync(short gameIdentifier, IReadOnlyList<string> rarityKeys, string wearSlug, CancellationToken cancellationToken)
    {
        var rows = await (
                from variant in context.Set<ItemVariant>().AsNoTracking()
                join price in context.Set<ReferencePrice>().AsNoTracking() on variant.Identifier equals price.VariantIdentifier
                join item in context.Set<Item>().AsNoTracking() on variant.ItemIdentifier equals item.Identifier
                join rarity in context.Set<Rarity>().AsNoTracking() on item.RarityIdentifier equals rarity.Identifier
                where variant.GameIdentifier == gameIdentifier && variant.Slug == wearSlug && rarityKeys.Contains(rarity.RarityKey) && price.Price > 0m
                select new { item.Identifier, rarity.RarityKey, item.Name, item.Slug, item.ImageSourceUrl, Price = price.Price!.Value })
            .ToListAsync(cancellationToken);
        var paths = await context.Set<PageIndexState>()
            .AsNoTracking()
            .Where(state => state.PageType == PageType.Item && state.GameIdentifier == gameIdentifier && state.State != IndexState.Hidden && state.EntityIdentifier != null)
            .Select(state => new { Identifier = state.EntityIdentifier!.Value, state.UrlPath })
            .ToDictionaryAsync(state => state.Identifier, state => state.UrlPath, cancellationToken);

        return [.. rows
            .OrderBy(row => row.Price)
            .ThenBy(row => row.Name, StringComparer.Ordinal)
            .Select(row => new RarityPriceReadModel(row.RarityKey, row.Name, row.Slug, paths.GetValueOrDefault(row.Identifier), row.ImageSourceUrl, row.Price))];
    }
}
