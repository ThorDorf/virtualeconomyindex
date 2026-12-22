using System.Globalization;
using Microsoft.EntityFrameworkCore;
using VirtualEconomyIndex.Data.Context;
using VirtualEconomyIndex.Domain.Catalogue;
using VirtualEconomyIndex.Domain.Pricing;
using VirtualEconomyIndex.Domain.Site;

namespace VirtualEconomyIndex.Data.Queries.Catalogue;

/// <summary>Reads the most expensive item of every category in one statement; the price is that of the default variant, as on the item lists.</summary>
internal sealed class DearestItemQuery(VirtualEconomyIndexDbContext context, ICachedQuery cachedQuery) : IDearestItemQuery
{
    private const string CacheKeyPrefix = "DearestItem";

    public async Task<IReadOnlyDictionary<string, DearestItemReadModel>> GetAsync(short gameIdentifier, CancellationToken cancellationToken) =>
        await cachedQuery.GetOrCreateAsync(
            string.Create(CultureInfo.InvariantCulture, $"{CacheKeyPrefix}:{gameIdentifier}"),
            QueryCachePolicyNames.ItemList,
            [CacheTags.Prices(gameIdentifier), CacheTags.Catalogue(gameIdentifier)],
            token => ReadAsync(gameIdentifier, token),
            cancellationToken) ?? [];

    private async Task<Dictionary<string, DearestItemReadModel>?> ReadAsync(short gameIdentifier, CancellationToken cancellationToken)
    {
        var rows = await (
                from item in context.Set<Item>().AsNoTracking()
                join referencePrice in context.Set<ReferencePrice>().AsNoTracking()
                    on item.DefaultVariantIdentifier equals (int?)referencePrice.VariantIdentifier
                where item.GameIdentifier == gameIdentifier
                    && item.CategoryIdentifier != null
                    && referencePrice.Price != null
                    && context.Set<PageIndexState>().Any(state =>
                        state.PageType == PageType.Item && state.EntityIdentifier == item.Identifier && state.State != IndexState.Hidden)
                select new { item.CategoryIdentifier, item.Category!.Path, item.Identifier, item.Name, Price = referencePrice.Price!.Value })
            .GroupBy(row => row.CategoryIdentifier)
            .Select(category => category.OrderByDescending(row => row.Price).ThenBy(row => row.Identifier).First())
            .ToListAsync(cancellationToken);

        // The dearest item of "weapons/swords" also stands for "weapons" when nothing there costs more.
        var dearest = new Dictionary<string, DearestItemReadModel>(StringComparer.Ordinal);
        foreach (var row in rows.OrderByDescending(row => row.Price))
        {
            for (var path = row.Path; path.Length > 0; path = path[..Math.Max(0, path.LastIndexOf('/'))])
            {
                dearest.TryAdd(path, new DearestItemReadModel(row.Name, row.Price));
            }
        }

        return dearest;
    }
}
