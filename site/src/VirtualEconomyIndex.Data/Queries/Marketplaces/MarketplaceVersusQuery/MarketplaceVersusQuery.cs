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
/// <c>marketplace:{firstId}</c> and <c>marketplace:{secondId}</c>), the price differences over all overlapping variants
/// (the first side by <c>ix_marketplace_listing_summaries_marketplace_last_seen</c>, the second by primary key) and the sample items.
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

        // Two large marketplaces share more than twenty thousand variants: the database calculates, instead of sending every price.
        // The variants are those of the main game, as in MainGameVariants.
        MarketplaceVersusDifferencesRow differences = (await context.Database
                .SqlQuery<MarketplaceVersusDifferencesRow>($"""
                    WITH pair AS (
                        SELECT first.lowest_price AS first_price, second.lowest_price AS second_price,
                            (second.lowest_price - first.lowest_price) * 100 / first.lowest_price AS difference
                        FROM marketplace_listing_summaries AS first
                        JOIN marketplace_listing_summaries AS second
                            ON second.variant_identifier = first.variant_identifier AND second.marketplace_identifier = {secondIdentifier}
                        JOIN item_variants AS variant ON variant.identifier = first.variant_identifier
                        WHERE first.marketplace_identifier = {firstIdentifier}
                            AND first.last_seen_at_utc >= {currentAfterUtc} AND first.lowest_price > 0
                            AND second.last_seen_at_utc >= {currentAfterUtc} AND second.lowest_price IS NOT NULL
                            AND variant.game_identifier IN (SELECT game.identifier FROM games AS game WHERE game.sort_order = (SELECT MIN(sort_order) FROM games))
                    ), ranked AS (
                        SELECT first_price, second_price, difference, ROW_NUMBER() OVER (ORDER BY difference) AS place, COUNT(*) OVER () AS total
                        FROM pair
                    )
                    SELECT COUNT(*) AS PairCount,
                        AVG(difference) AS AverageDifference,
                        AVG(CASE WHEN place IN (FLOOR((total + 1) / 2), FLOOR((total + 2) / 2)) THEN difference END) AS MedianDifference,
                        COUNT(CASE WHEN first_price < second_price THEN 1 END) AS CheaperFirstCount,
                        COUNT(CASE WHEN second_price < first_price THEN 1 END) AS CheaperSecondCount
                    FROM ranked
                    """)
                .ToListAsync(cancellationToken))
            .Single();

        IReadOnlyList<MarketplaceVersusSampleItemReadModel> sampleItems = differences.PairCount == 0
            ? []
            : await ReadSampleItemsAsync(scope, currentAfterUtc, cancellationToken);

        return new MarketplaceVersusReadModel(
            scope.First,
            scope.Second,
            string.CompareOrdinal(scope.First.Slug, scope.Second.Slug) < 0,
            (int)differences.PairCount,
            differences.AverageDifference is { } average ? Round(average) : null,
            differences.MedianDifference is { } median ? Round(median) : null,
            (int)differences.CheaperFirstCount,
            (int)differences.CheaperSecondCount,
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
                    VariantSlug = variant.Slug,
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
                VariantSlug = row.VariantSlug,
                ImageSourceUrl = row.ImageSourceUrl,
            })
            .ToList();
    }

    private static decimal Round(decimal value) => decimal.Round(value, PercentDecimals, MidpointRounding.AwayFromZero);
}
