using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Data.Context;
using VirtualEconomyIndex.Domain.Catalogue;
using VirtualEconomyIndex.Domain.Pricing;
using VirtualEconomyIndex.Domain.Site;

namespace VirtualEconomyIndex.Data.Queries.Catalogue;

internal sealed class SurpriseItemQuery(
    VirtualEconomyIndexDbContext context,
    ICachedQuery cachedQuery,
    TimeProvider timeProvider,
    IOptions<FreshnessOptions> freshnessOptions,
    IOptions<SurpriseItemQueryOptions> options) : ISurpriseItemQuery
{
    /// <summary>So many times the pool is read, because items without a line drop out of it.</summary>
    private const int CandidateFactor = 3;

    private const string CacheKeyPrefix = "SurpriseItems";

    public async Task<IReadOnlyList<string>> GetItemSlugsAsync(string gameSlug, CancellationToken cancellationToken)
    {
        ArgumentException.ThrowIfNullOrEmpty(gameSlug);

        var slugs = await cachedQuery.GetOrCreateAsync(
            $"{CacheKeyPrefix}:{gameSlug}",
            QueryCachePolicyNames.ItemPage,
            [],
            async token => await ReadAsync(gameSlug, token),
            cancellationToken);
        return slugs ?? [];
    }

    private async Task<string[]> ReadAsync(string gameSlug, CancellationToken cancellationToken)
    {
        var expiredBeforeUtc = timeProvider.GetUtcNow().UtcDateTime.AddMinutes(-freshnessOptions.Value.ExpiredAfterMinutes);

        var gameHasPictures = await context.Set<Item>().AsNoTracking()
            .AnyAsync(item => item.Game!.Slug == gameSlug && item.ImageSourceUrl != null && item.ImageSourceUrl != string.Empty, cancellationToken);

        var settings = options.Value;
        var classKeys = settings.ClassKeys.GetValueOrDefault(gameSlug) ?? [];

        var candidates = await (
                from item in context.Set<Item>().AsNoTracking()
                join referencePrice in context.Set<ReferencePrice>().AsNoTracking()
                    on item.DefaultVariantIdentifier equals (int?)referencePrice.VariantIdentifier
                join summary in context.Set<MarketplaceListingSummary>().AsNoTracking()
                    on new { VariantIdentifier = referencePrice.VariantIdentifier, MarketplaceIdentifier = referencePrice.LowestMarketplaceIdentifier }
                    equals new { VariantIdentifier = summary.VariantIdentifier, MarketplaceIdentifier = (short?)summary.MarketplaceIdentifier }
                join state in context.Set<PageIndexState>().AsNoTracking()
                    on item.Identifier equals state.EntityIdentifier
                where item.Game!.Slug == gameSlug
                    && (!gameHasPictures || (item.ImageSourceUrl != null && item.ImageSourceUrl != string.Empty))
                    && (classKeys.Length == 0 || classKeys.Contains(item.ItemClass!.ClassKey))
                    && referencePrice.Price != null
                    && summary.LastSeenAtUtc >= expiredBeforeUtc
                    && state.PageType == PageType.Item
                    && state.State != IndexState.Hidden
                orderby referencePrice.ListedValue descending, referencePrice.Price descending, item.Identifier
                select new { item.Slug, referencePrice.VariantIdentifier })
            .Take(settings.PoolSize * CandidateFactor)
            .ToListAsync(cancellationToken);

        var variantIdentifiers = candidates.Select(candidate => candidate.VariantIdentifier).ToList();
        var withLine = (await context.Set<ReferencePriceDaily>().AsNoTracking()
                .Where(daily => variantIdentifiers.Contains(daily.VariantIdentifier) && daily.ClosePrice != null)
                .GroupBy(daily => daily.VariantIdentifier)
                .Select(days => new { VariantIdentifier = days.Key, Days = days.Count(), Lowest = days.Min(daily => daily.ClosePrice), Highest = days.Max(daily => daily.ClosePrice) })
                .ToListAsync(cancellationToken))
            .Where(line => line.Days >= settings.MinimumHistoryDays && line.Highest >= line.Lowest * (1m + (settings.MinimumMovePercent / 100m)))
            .Select(line => line.VariantIdentifier)
            .ToHashSet();

        return (withLine.Count >= settings.MinimumItemsWithLine
                ? candidates.Where(candidate => withLine.Contains(candidate.VariantIdentifier))
                : candidates)
            .Take(settings.PoolSize)
            .Select(candidate => candidate.Slug)
            .ToArray();
    }
}
