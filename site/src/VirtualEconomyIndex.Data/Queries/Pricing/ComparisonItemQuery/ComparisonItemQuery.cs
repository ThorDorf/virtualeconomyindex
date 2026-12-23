#pragma warning disable IDE0130 // The namespace is the project name plus the area folder (conventions of workstream DAT).
using System.Globalization;
using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore;
using VirtualEconomyIndex.Data.Context;
using VirtualEconomyIndex.Domain.Catalogue;
using VirtualEconomyIndex.Domain.Pricing;
using VirtualEconomyIndex.Domain.Site;

namespace VirtualEconomyIndex.Data.Queries.Pricing;

/// <summary>One statement each: items by their unique game and slug, with their default variant.</summary>
internal sealed class ComparisonItemQuery(VirtualEconomyIndexDbContext context, ICachedQuery cachedQuery) : IComparisonItemQuery
{
    private const string CacheKeyPrefix = "ComparisonItem";

    public async Task<ComparisonItemReadModel?> GetAsync(short gameIdentifier, string itemSlug, CancellationToken cancellationToken)
    {
        ArgumentException.ThrowIfNullOrEmpty(itemSlug);

        return await cachedQuery.GetOrCreateAsync(
            string.Create(CultureInfo.InvariantCulture, $"{CacheKeyPrefix}:{gameIdentifier}:{itemSlug}"),
            QueryCachePolicyNames.ItemPage,
            [CacheTags.Prices(gameIdentifier)],
            token => Read(item => item.GameIdentifier == gameIdentifier && item.Slug == itemSlug).FirstOrDefaultAsync(token),
            cancellationToken);
    }

    public async Task<IReadOnlyList<ComparisonItemReadModel>> GetWithHistoryAsync(short gameIdentifier, IReadOnlyList<string> itemSlugs, DateOnly oldestDay, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(itemSlugs);
        if (itemSlugs.Count == 0)
        {
            return [];
        }

        return await cachedQuery.GetOrCreateAsync(
            string.Create(CultureInfo.InvariantCulture, $"{CacheKeyPrefix}s:{gameIdentifier}:{oldestDay:yyyyMMdd}:{string.Join(',', itemSlugs)}"),
            QueryCachePolicyNames.ItemPage,
            [CacheTags.Prices(gameIdentifier)],
            async token =>
            {
                var found = await Read(item => item.GameIdentifier == gameIdentifier
                        && itemSlugs.Contains(item.Slug)
                        && context.Set<ReferencePriceDaily>().Any(day =>
                            day.VariantIdentifier == item.DefaultVariantIdentifier && day.PriceDate <= oldestDay && day.ClosePrice > 0m))
                    .ToListAsync(token);
                var positions = itemSlugs.Select((slug, position) => (slug, position)).ToDictionary(entry => entry.slug, entry => entry.position, StringComparer.Ordinal);
                return found.OrderBy(item => positions[item.Slug]).ToList();
            },
            cancellationToken) ?? [];
    }

    private IQueryable<ComparisonItemReadModel> Read(Expression<Func<Item, bool>> condition) =>
        from item in context.Set<Item>().AsNoTracking().Where(condition)
        join variant in context.Set<ItemVariant>().AsNoTracking()
            on item.DefaultVariantIdentifier equals (int?)variant.Identifier
        join referencePrice in context.Set<ReferencePrice>().AsNoTracking()
            on variant.Identifier equals referencePrice.VariantIdentifier
        select new ComparisonItemReadModel(
            item.Slug,
            item.Name,
            item.ImageSourceUrl,
            variant.Identifier,
            variant.Slug,
            variant.Label,
            context.Set<PageIndexState>().Any(state =>
                state.PageType == PageType.Item && state.EntityIdentifier == item.Identifier && state.State != IndexState.Hidden));
}
