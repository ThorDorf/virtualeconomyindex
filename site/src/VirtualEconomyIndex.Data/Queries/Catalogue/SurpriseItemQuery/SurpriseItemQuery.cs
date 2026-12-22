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
    IOptions<FreshnessOptions> freshnessOptions) : ISurpriseItemQuery
{
    /// <summary>Keeps the cached list small in a large catalogue; each refresh draws other items.</summary>
    private const int MaximumItemCount = 1000;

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

        return await (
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
                    && referencePrice.Price != null
                    && summary.LastSeenAtUtc >= expiredBeforeUtc
                    && state.PageType == PageType.Item
                    && state.State != IndexState.Hidden
                orderby EF.Functions.Random()
                select item.Slug)
            .Take(MaximumItemCount)
            .ToArrayAsync(cancellationToken);
    }
}
