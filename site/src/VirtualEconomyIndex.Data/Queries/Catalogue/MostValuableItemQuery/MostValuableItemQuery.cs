using Microsoft.EntityFrameworkCore;
using VirtualEconomyIndex.Data.Context;
using VirtualEconomyIndex.Domain.Catalogue;
using VirtualEconomyIndex.Domain.Pricing;
using VirtualEconomyIndex.Domain.Site;

namespace VirtualEconomyIndex.Data.Queries.Catalogue;

internal sealed class MostValuableItemQuery(VirtualEconomyIndexDbContext context, ICachedQuery cachedQuery) : IMostValuableItemQuery
{
    private const string CacheKeyPrefix = "MostValuableItems";
    private const char PathSeparator = '/';

    public async Task<IReadOnlyDictionary<string, MostValuableItemReadModel>> GetAsync(string gameSlug, CancellationToken cancellationToken)
    {
        ArgumentException.ThrowIfNullOrEmpty(gameSlug);

        var items = await cachedQuery.GetOrCreateAsync(
            $"{CacheKeyPrefix}:{gameSlug}",
            QueryCachePolicyNames.GameHub,
            [],
            async token => await ReadAsync(gameSlug, token),
            cancellationToken);
        return (items ?? []).ToDictionary(item => item.CategoryPath, StringComparer.Ordinal);
    }

    private async Task<MostValuableItemReadModel[]> ReadAsync(string gameSlug, CancellationToken cancellationToken)
    {
        var rows = await (
                from item in context.Set<Item>().AsNoTracking()
                join category in context.Set<ItemCategory>().AsNoTracking()
                    on item.CategoryIdentifier equals (int?)category.Identifier
                join referencePrice in context.Set<ReferencePrice>().AsNoTracking()
                    on item.DefaultVariantIdentifier equals (int?)referencePrice.VariantIdentifier
                join state in context.Set<PageIndexState>().AsNoTracking()
                    on item.Identifier equals state.EntityIdentifier
                where item.Game!.Slug == gameSlug
                    && referencePrice.Price != null
                    && state.PageType == PageType.Item
                    && state.State != IndexState.Hidden
                select new { category.Path, item.Name, Price = referencePrice.Price!.Value })
            .ToListAsync(cancellationToken);

        return [.. rows
            .GroupBy(row => row.Path.Split(PathSeparator)[0], StringComparer.Ordinal)
            .Select(category => (Path: category.Key, Item: category.OrderByDescending(row => row.Price).ThenBy(row => row.Name, StringComparer.Ordinal).First()))
            .Select(entry => new MostValuableItemReadModel(entry.Path, entry.Item.Name, entry.Item.Price))];
    }
}
