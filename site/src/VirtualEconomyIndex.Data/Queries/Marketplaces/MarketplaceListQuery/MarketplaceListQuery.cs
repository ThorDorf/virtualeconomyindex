#pragma warning disable IDE0130 // The namespace is the project name plus the area folder (conventions of workstream DAT).
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Data.Context;
using VirtualEconomyIndex.Data.Fees;
using VirtualEconomyIndex.Domain.Pricing;

namespace VirtualEconomyIndex.Data.Queries.Marketplaces;

/// <summary>
/// Reads the list in three statements: the displayed marketplaces with the time of their newest summary; the coverage
/// (current, priced summaries per marketplace, by <c>ix_marketplace_listing_summaries_marketplace_last_seen</c>); and the
/// priced reference prices grouped by the marketplace holding the lowest ask. Both count the items of <see cref="MarketplaceComparedGame"/>. Fees come from <see cref="IMarketplaceFeeScheduleProvider"/>.
/// </summary>
internal sealed class MarketplaceListQuery : IMarketplaceListQuery
{
    private const string CacheKey = "MarketplaceList";
    private const int ShareDecimals = 4;

    private readonly VirtualEconomyIndexDbContext context;
    private readonly ICachedQuery cachedQuery;
    private readonly TimeProvider timeProvider;
    private readonly FreshnessOptions freshnessOptions;
    private readonly IMarketplaceFeeScheduleProvider feeScheduleProvider;

    public MarketplaceListQuery(
        VirtualEconomyIndexDbContext context,
        ICachedQuery cachedQuery,
        TimeProvider timeProvider,
        IOptions<FreshnessOptions> freshnessOptions,
        IMarketplaceFeeScheduleProvider feeScheduleProvider)
    {
        ArgumentNullException.ThrowIfNull(freshnessOptions);

        this.context = context ?? throw new ArgumentNullException(nameof(context));
        this.cachedQuery = cachedQuery ?? throw new ArgumentNullException(nameof(cachedQuery));
        this.timeProvider = timeProvider ?? throw new ArgumentNullException(nameof(timeProvider));
        this.freshnessOptions = freshnessOptions.Value;
        this.feeScheduleProvider = feeScheduleProvider ?? throw new ArgumentNullException(nameof(feeScheduleProvider));
    }

    public async Task<MarketplaceListReadModel> GetAsync(CancellationToken cancellationToken)
    {
        MarketplaceListReadModel? readModel = await ReadCachedAsync(cancellationToken);
        return readModel ?? new MarketplaceListReadModel([]);
    }

    private async Task<MarketplaceListReadModel?> ReadCachedAsync(CancellationToken cancellationToken)
    {
        MarketplaceListReadModel? loaded = null;

        // The untagged scope entry caches the marketplace identifiers; on a miss its factory also stores the list under
        // their tags, so a cold call still runs three statements.
        MarketplaceListTagScope? scope = await cachedQuery.GetOrCreateAsync(
            $"{CacheKey}:Scope",
            QueryCachePolicyNames.Marketplace,
            [],
            async token =>
            {
                loaded = await LoadAsync(token);
                var created = new MarketplaceListTagScope(loaded.Marketplaces.Select(entry => entry.MarketplaceIdentifier).ToArray());
                await cachedQuery.GetOrCreateAsync(CacheKey, QueryCachePolicyNames.Marketplace, CreateTags(created), _ => Task.FromResult<MarketplaceListReadModel?>(loaded), token);
                return created;
            },
            cancellationToken);

        return await cachedQuery.GetOrCreateAsync(
            CacheKey,
            QueryCachePolicyNames.Marketplace,
            CreateTags(scope!),
            async token => await LoadAsync(token),
            cancellationToken);
    }

    private static string[] CreateTags(MarketplaceListTagScope scope) =>
        scope.MarketplaceIdentifiers.Select(CacheTags.Marketplace).ToArray();

    private async Task<MarketplaceListReadModel> LoadAsync(CancellationToken cancellationToken)
    {
        DateTime nowUtc = timeProvider.GetUtcNow().UtcDateTime;
        DateTime staleBeforeUtc = nowUtc.AddMinutes(-freshnessOptions.StaleAfterMinutes);

        List<MarketplaceListQuerySourceRow> marketplaces = await context.Set<Marketplace>()
            .AsNoTracking()
            .Where(marketplace => marketplace.IsDisplayed && marketplace.MarketplaceType != MarketplaceType.InGameExchange && marketplace.MarketplaceType != MarketplaceType.PriceAggregator)
            .OrderBy(marketplace => marketplace.Name)
            .ThenBy(marketplace => marketplace.Identifier)
            .Select(marketplace => new MarketplaceListQuerySourceRow(
                marketplace.Identifier,
                marketplace.ConnectorName,
                marketplace.Name,
                marketplace.Slug,
                marketplace.WebsiteUrl,
                marketplace.MarketplaceType,
                context.Set<MarketplaceListingSummary>()
                    .Where(summary => summary.MarketplaceIdentifier == marketplace.Identifier)
                    .Max(summary => (DateTime?)summary.LastSeenAtUtc)))
            .ToListAsync(cancellationToken);

        if (marketplaces.Count == 0)
        {
            return new MarketplaceListReadModel([]);
        }

        IQueryable<int> comparedVariants = MarketplaceComparedGame.ReadVariantIdentifiers(context);
        Dictionary<short, int> coverage = (await context.Set<MarketplaceListingSummary>()
            .AsNoTracking()
            .Where(summary => summary.LastSeenAtUtc >= staleBeforeUtc && summary.LowestPrice != null
                    && comparedVariants.Contains(summary.VariantIdentifier))
            .GroupBy(summary => summary.MarketplaceIdentifier)
            .Select(group => new MarketplaceListQueryCoverageRow(group.Key, group.Count()))
            .ToListAsync(cancellationToken))
            .ToDictionary(row => row.MarketplaceIdentifier, row => row.VariantCount);

        List<MarketplaceListQueryCheapestRow> cheapestRows = await context.Set<ReferencePrice>()
            .AsNoTracking()
            .Where(referencePrice => referencePrice.Price != null
                    && comparedVariants.Contains(referencePrice.VariantIdentifier))
            .GroupBy(referencePrice => referencePrice.LowestMarketplaceIdentifier)
            .Select(group => new MarketplaceListQueryCheapestRow(group.Key, group.Count()))
            .ToListAsync(cancellationToken);

        int pricedTotal = cheapestRows.Sum(row => row.RowCount);
        Dictionary<short, int> cheapestCounts = cheapestRows
            .Where(row => row.LowestMarketplaceIdentifier is not null)
            .ToDictionary(row => row.LowestMarketplaceIdentifier!.Value, row => row.RowCount);

        var entries = marketplaces
            .Select(row =>
            {
                int cheapestCount = cheapestCounts.GetValueOrDefault(row.Identifier);
                decimal cheapestShare = pricedTotal == 0
                    ? 0m
                    : decimal.Round((decimal)cheapestCount / pricedTotal, ShareDecimals, MidpointRounding.AwayFromZero);

                return new MarketplaceListEntryReadModel(
                    row.Identifier,
                    row.ConnectorName,
                    row.Name,
                    row.Slug,
                    row.WebsiteUrl,
                    row.MarketplaceType,
                    feeScheduleProvider.Get(row.ConnectorName),
                    coverage.GetValueOrDefault(row.Identifier),
                    cheapestCount,
                    cheapestShare,
                    row.LastSeenAtUtc is { } lastSeen ? DateTime.SpecifyKind(lastSeen, DateTimeKind.Utc) : null);
            })
            .ToList();

        return new MarketplaceListReadModel(entries);
    }
}
