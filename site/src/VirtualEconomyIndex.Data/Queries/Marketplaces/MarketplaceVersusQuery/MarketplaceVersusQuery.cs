#pragma warning disable IDE0130 // The namespace is the project name plus the area folder (conventions of workstream DAT).
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Data.Context;
using VirtualEconomyIndex.Data.Fees;
using VirtualEconomyIndex.Domain.Catalogue;
using VirtualEconomyIndex.Domain.Pricing;

namespace VirtualEconomyIndex.Data.Queries.Marketplaces;

/// <summary>
/// Reads the comparison in at most 3 statements: the two marketplaces (cached on their own so the page carries the tags
/// <c>marketplace:{firstId}</c> and <c>marketplace:{secondId}</c>), the price differences of every overlapping variant
/// (the first side by <c>ix_marketplace_listing_summaries_marketplace_last_seen</c>, the second by primary key; the
/// average and the median are computed in memory) and the sample items.
/// </summary>
internal sealed class MarketplaceVersusQuery : IMarketplaceVersusQuery
{
    internal const int SampleItemCount = 50;
    internal const int MinimumSampleLiquidityScore = 50;

    /// <summary>Below this price one cent is a large percentage, so the largest differences would all be items worth cents.</summary>
    internal const decimal MinimumSamplePrice = 1m;

    internal const int PercentDecimals = 4;

    private const string CacheKeyPrefix = "MarketplaceVersus";
    private const string ScopeCacheKeyPrefix = "MarketplaceVersusScope";
    private const decimal Hundred = 100m;

    private static readonly string[] NoTags = [];

    private readonly VirtualEconomyIndexDbContext context;
    private readonly ICachedQuery cachedQuery;
    private readonly TimeProvider timeProvider;
    private readonly FreshnessOptions freshnessOptions;
    private readonly MarketplaceGapOptions gapOptions;
    private readonly IMarketplaceFeeScheduleProvider feeScheduleProvider;

    public MarketplaceVersusQuery(
        VirtualEconomyIndexDbContext context,
        ICachedQuery cachedQuery,
        TimeProvider timeProvider,
        IOptions<FreshnessOptions> freshnessOptions,
        IOptions<MarketplaceGapOptions> gapOptions,
        IMarketplaceFeeScheduleProvider feeScheduleProvider)
    {
        ArgumentNullException.ThrowIfNull(freshnessOptions);
        ArgumentNullException.ThrowIfNull(gapOptions);

        this.context = context ?? throw new ArgumentNullException(nameof(context));
        this.cachedQuery = cachedQuery ?? throw new ArgumentNullException(nameof(cachedQuery));
        this.timeProvider = timeProvider ?? throw new ArgumentNullException(nameof(timeProvider));
        this.freshnessOptions = freshnessOptions.Value;
        this.gapOptions = gapOptions.Value;
        this.feeScheduleProvider = feeScheduleProvider ?? throw new ArgumentNullException(nameof(feeScheduleProvider));
    }

    public async Task<MarketplaceVersusReadModel?> GetAsync(string firstSlug, string secondSlug, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(firstSlug);
        ArgumentNullException.ThrowIfNull(secondSlug);

        if (string.Equals(firstSlug, secondSlug, StringComparison.Ordinal))
        {
            return null;
        }

        MarketplaceVersusCacheScope? scope = await cachedQuery.GetOrCreateAsync(
            $"{ScopeCacheKeyPrefix}:{firstSlug}:{secondSlug}",
            QueryCachePolicyNames.Marketplace,
            NoTags,
            token => ReadScopeAsync(firstSlug, secondSlug, token),
            cancellationToken);

        if (scope is null)
        {
            return null;
        }

        return await cachedQuery.GetOrCreateAsync(
            $"{CacheKeyPrefix}:{firstSlug}:{secondSlug}",
            QueryCachePolicyNames.Marketplace,
            [CacheTags.Marketplace(scope.First.Identifier), CacheTags.Marketplace(scope.Second.Identifier)],
            token => ReadAsync(scope, token),
            cancellationToken);
    }

    private async Task<MarketplaceVersusCacheScope?> ReadScopeAsync(string firstSlug, string secondSlug, CancellationToken cancellationToken)
    {
        var rows = await context.Set<Marketplace>()
            .AsNoTracking()
            .Where(marketplace => marketplace.IsDisplayed && marketplace.MarketplaceType != MarketplaceType.InGameExchange && marketplace.MarketplaceType != MarketplaceType.PriceAggregator && (marketplace.Slug == firstSlug || marketplace.Slug == secondSlug))
            .Select(marketplace => new
            {
                marketplace.Identifier,
                marketplace.ConnectorName,
                marketplace.Name,
                marketplace.Slug,
                marketplace.MarketplaceType,
            })
            .ToListAsync(cancellationToken);

        var first = rows.FirstOrDefault(row => string.Equals(row.Slug, firstSlug, StringComparison.Ordinal));
        var second = rows.FirstOrDefault(row => string.Equals(row.Slug, secondSlug, StringComparison.Ordinal));
        if (first is null || second is null)
        {
            return null;
        }

        return new MarketplaceVersusCacheScope(
            new MarketplaceVersusMarketplaceReadModel(first.Identifier, first.Name, first.Slug, first.MarketplaceType, feeScheduleProvider.Get(first.ConnectorName)),
            new MarketplaceVersusMarketplaceReadModel(second.Identifier, second.Name, second.Slug, second.MarketplaceType, feeScheduleProvider.Get(second.ConnectorName)));
    }

    private async Task<MarketplaceVersusReadModel?> ReadAsync(MarketplaceVersusCacheScope scope, CancellationToken cancellationToken)
    {
        DateTime currentAfterUtc = timeProvider.GetUtcNow().UtcDateTime.AddMinutes(-freshnessOptions.StaleAfterMinutes);
        short firstIdentifier = scope.First.Identifier;
        short secondIdentifier = scope.Second.Identifier;

        IQueryable<int> comparedVariants = MainGameVariants.Identifiers(context);
        var overlap =
            from first in context.Set<MarketplaceListingSummary>().AsNoTracking()
            join second in context.Set<MarketplaceListingSummary>().AsNoTracking()
                on new { first.VariantIdentifier, MarketplaceIdentifier = secondIdentifier }
                equals new { second.VariantIdentifier, second.MarketplaceIdentifier }
            where first.MarketplaceIdentifier == firstIdentifier
                && first.LastSeenAtUtc >= currentAfterUtc
                && first.LowestPrice != null
                && first.LowestPrice > 0m
                && second.LastSeenAtUtc >= currentAfterUtc
                && second.LowestPrice != null
                && comparedVariants.Contains(first.VariantIdentifier)
            select new { first, second };

        List<(decimal First, decimal Second)> pricePairs = (await overlap
                .Select(pair => new { FirstPrice = pair.first.LowestPrice!.Value, SecondPrice = pair.second.LowestPrice!.Value })
                .ToListAsync(cancellationToken))
            .Select(pair => (pair.FirstPrice, pair.SecondPrice))
            .ToList();

        List<decimal> differences = pricePairs.Select(pair => (pair.Second - pair.First) / pair.First * Hundred).ToList();
        int cheaperFirst = pricePairs.Count(pair => pair.First < pair.Second);
        int cheaperSecond = pricePairs.Count(pair => pair.Second < pair.First);

        IReadOnlyList<MarketplaceVersusSampleItemReadModel> sampleItems = pricePairs.Count == 0
            ? []
            : await ReadSampleItemsAsync(scope, currentAfterUtc, cancellationToken);

        return new MarketplaceVersusReadModel(
            scope.First,
            scope.Second,
            string.CompareOrdinal(scope.First.Slug, scope.Second.Slug) < 0,
            pricePairs.Count,
            differences.Count == 0 ? null : Round(differences.Average()),
            differences.Count == 0 ? null : Round(Median(differences)),
            cheaperFirst,
            cheaperSecond,
            sampleItems);
    }

    private async Task<IReadOnlyList<MarketplaceVersusSampleItemReadModel>> ReadSampleItemsAsync(
        MarketplaceVersusCacheScope scope,
        DateTime currentAfterUtc,
        CancellationToken cancellationToken)
    {
        short firstIdentifier = scope.First.Identifier;
        short secondIdentifier = scope.Second.Identifier;
        decimal maximumFactor = gapOptions.MaximumFactorFromReferencePrice;

        IQueryable<int> comparedVariants = MainGameVariants.Identifiers(context);
        var rows = await (
                from first in context.Set<MarketplaceListingSummary>().AsNoTracking()
                join second in context.Set<MarketplaceListingSummary>().AsNoTracking()
                    on new { first.VariantIdentifier, MarketplaceIdentifier = secondIdentifier }
                    equals new { second.VariantIdentifier, second.MarketplaceIdentifier }
                join referencePrice in context.Set<ReferencePrice>().AsNoTracking() on first.VariantIdentifier equals referencePrice.VariantIdentifier
                join variant in context.Set<ItemVariant>().AsNoTracking() on first.VariantIdentifier equals variant.Identifier
                join item in context.Set<Item>().AsNoTracking() on variant.ItemIdentifier equals item.Identifier
                where first.MarketplaceIdentifier == firstIdentifier
                    && first.LastSeenAtUtc >= currentAfterUtc
                    && first.LowestPrice != null
                    && first.LowestPrice > 0m
                    && second.LastSeenAtUtc >= currentAfterUtc
                    && second.LowestPrice != null
                    && comparedVariants.Contains(first.VariantIdentifier)
                    && referencePrice.LiquidityScore >= MinimumSampleLiquidityScore
                    && referencePrice.Price >= MinimumSamplePrice
                    && first.LowestPrice <= referencePrice.Price * maximumFactor
                    && second.LowestPrice <= referencePrice.Price * maximumFactor
                    && first.LowestPrice * maximumFactor >= referencePrice.Price
                    && second.LowestPrice * maximumFactor >= referencePrice.Price

                // Against the higher of the two, so that a gap counts the same whichever side is cheaper.
                let gap = second.LowestPrice!.Value > first.LowestPrice!.Value
                    ? (second.LowestPrice!.Value - first.LowestPrice!.Value) / second.LowestPrice!.Value
                    : (first.LowestPrice!.Value - second.LowestPrice!.Value) / first.LowestPrice!.Value
                orderby gap descending, variant.Identifier
                select new
                {
                    ItemName = item.Name,
                    ItemSlug = item.Slug,
                    item.ImageSourceUrl,
                    GameSlug = item.Game!.Slug,
                    VariantLabel = variant.Label,
                    FirstPrice = first.LowestPrice!.Value,
                    FirstObservedAtUtc = first.LastSeenAtUtc,
                    SecondPrice = second.LowestPrice!.Value,
                    SecondObservedAtUtc = second.LastSeenAtUtc,
                    CurrencyCode = first.Marketplace!.QuoteCurrency!.Code,
                    SecondCurrencyCode = second.Marketplace!.QuoteCurrency!.Code,
                })
            .Take(SampleItemCount)
            .ToListAsync(cancellationToken);

        return rows
            .Select(row => new MarketplaceVersusSampleItemReadModel(
                row.ItemName,
                row.ItemSlug,
                row.VariantLabel,
                new PriceReadModel(row.FirstPrice, row.CurrencyCode, scope.First.Name, scope.First.Slug, DateTime.SpecifyKind(row.FirstObservedAtUtc, DateTimeKind.Utc)),
                new PriceReadModel(row.SecondPrice, row.SecondCurrencyCode, scope.Second.Name, scope.Second.Slug, DateTime.SpecifyKind(row.SecondObservedAtUtc, DateTimeKind.Utc)),
                Round((row.SecondPrice - row.FirstPrice) / row.FirstPrice * Hundred))
            {
                GameSlug = row.GameSlug,
                ImageSourceUrl = row.ImageSourceUrl,
            })
            .ToList();
    }

    private static decimal Median(List<decimal> values)
    {
        List<decimal> sorted = [.. values.Order()];
        int middle = sorted.Count / 2;
        return sorted.Count % 2 == 1 ? sorted[middle] : (sorted[middle - 1] + sorted[middle]) / 2m;
    }

    private static decimal Round(decimal value) => decimal.Round(value, PercentDecimals, MidpointRounding.AwayFromZero);
}
