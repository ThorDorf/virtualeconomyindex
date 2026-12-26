#pragma warning disable IDE0130 // The namespace is the project name plus the area folder (conventions of workstream DAT).
using Microsoft.EntityFrameworkCore;
using VirtualEconomyIndex.Data.Context;
using VirtualEconomyIndex.Domain.Catalogue;
using VirtualEconomyIndex.Domain.Pricing;
using VirtualEconomyIndex.Domain.Site;

namespace VirtualEconomyIndex.Data.Queries.Pricing;

/// <summary>Two statements when uncached: the game and the prices of its variants.</summary>
internal sealed class WearPriceQuery(VirtualEconomyIndexDbContext context, ICachedQuery cachedQuery) : IWearPriceQuery
{
    private const string CacheKeyPrefix = "WearPrices";

    public async Task<IReadOnlyList<WearPriceReadModel>> GetAsync(string gameSlug, IReadOnlyList<string> wearSlugs, CancellationToken cancellationToken)
    {
        ArgumentException.ThrowIfNullOrEmpty(gameSlug);
        ArgumentNullException.ThrowIfNull(wearSlugs);

        var gameIdentifier = await CachedGameIdentifier.ReadAsync(context, cachedQuery, gameSlug, cancellationToken);

        return gameIdentifier is not { Value: var identifier }
            ? []
            : await cachedQuery.GetOrCreateAsync<IReadOnlyList<WearPriceReadModel>>(
                $"{CacheKeyPrefix}:{gameSlug}:{string.Join(',', wearSlugs)}",
                QueryCachePolicyNames.ItemList,
                [CacheTags.Prices(identifier), CacheTags.Catalogue(identifier)],
                async token => await ReadAsync(identifier, wearSlugs, token),
                cancellationToken) ?? [];
    }

    private async Task<List<WearPriceReadModel>> ReadAsync(short gameIdentifier, IReadOnlyList<string> wearSlugs, CancellationToken cancellationToken)
    {
        var rows = await (
                from variant in context.Set<ItemVariant>().AsNoTracking()
                join price in context.Set<ReferencePrice>().AsNoTracking() on variant.Identifier equals price.VariantIdentifier
                join item in context.Set<Item>().AsNoTracking() on variant.ItemIdentifier equals item.Identifier
                where variant.GameIdentifier == gameIdentifier && wearSlugs.Contains(variant.Slug) && price.Price > 0m
                select new { item.Identifier, item.Name, item.Slug, item.ImageSourceUrl, WearSlug = variant.Slug, Price = price.Price!.Value })
            .ToListAsync(cancellationToken);
        var paths = await context.Set<PageIndexState>()
            .AsNoTracking()
            .Where(state => state.PageType == PageType.Item && state.GameIdentifier == gameIdentifier && state.State != IndexState.Hidden && state.EntityIdentifier != null)
            .Select(state => new { Identifier = state.EntityIdentifier!.Value, state.UrlPath })
            .ToDictionaryAsync(state => state.Identifier, state => state.UrlPath, cancellationToken);

        return [.. rows
            .GroupBy(row => row.Identifier)
            .Select(group => new WearPriceReadModel(
                group.First().Name,
                group.First().Slug,
                paths.GetValueOrDefault(group.Key),
                group.First().ImageSourceUrl,
                group.ToDictionary(row => row.WearSlug, row => row.Price, StringComparer.Ordinal)))
            .OrderBy(item => item.ItemName, StringComparer.Ordinal)];
    }
}
