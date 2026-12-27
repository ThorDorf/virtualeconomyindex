#pragma warning disable IDE0130 // The namespace is the project name plus the area folder (conventions of workstream DAT).
using System.Globalization;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Data.Context;
using VirtualEconomyIndex.Data.Fees;
using VirtualEconomyIndex.Domain.Calculators.SteamMarketFee;
using VirtualEconomyIndex.Domain.Catalogue;
using VirtualEconomyIndex.Domain.Fees;
using VirtualEconomyIndex.Domain.Pricing;

namespace VirtualEconomyIndex.Data.Queries.Pricing;

/// <summary>
/// Reads the comparison in one statement: the variant, left joined to its priced, displayed and not expired listing
/// summaries (primary key prefix <c>variant_identifier</c>) with their marketplace and quote currency. Fees come from
/// <see cref="IMarketplaceFeeScheduleProvider"/>, totals and proceeds from <see cref="SellerProceedsCalculator"/>.
/// </summary>
internal sealed class MarketplaceComparisonQuery : IMarketplaceComparisonQuery
{
    private const string CacheKeyPrefix = "MarketplaceComparison";
    private const string ScopeCacheKeySuffix = "Scope";
    private const decimal CentsPerUnit = 100m;

    private static readonly string[] NoTags = [];

    private readonly VirtualEconomyIndexDbContext context;
    private readonly ICachedQuery cachedQuery;
    private readonly TimeProvider timeProvider;
    private readonly FreshnessOptions freshnessOptions;
    private readonly IMarketplaceFeeScheduleProvider feeScheduleProvider;

    public MarketplaceComparisonQuery(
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

    public async Task<MarketplaceComparisonReadModel?> GetAsync(int variantIdentifier, CancellationToken cancellationToken)
    {
        string cacheKey = string.Create(CultureInfo.InvariantCulture, $"{CacheKeyPrefix}:{variantIdentifier}");

        // The tags need the item and game of the variant, which only the statement returns. The scope entry (not tagged,
        // because a variant never changes its item or game) caches them; on a miss its factory also stores the comparison
        // under its tags, so a cold call still runs one statement.
        MarketplaceComparisonCacheScope? scope = await cachedQuery.GetOrCreateAsync(
            $"{cacheKey}:{ScopeCacheKeySuffix}",
            QueryCachePolicyNames.ItemPage,
            NoTags,
            async token =>
            {
                (MarketplaceComparisonCacheScope? loadedScope, MarketplaceComparisonReadModel? readModel) = await LoadAsync(variantIdentifier, token);
                if (loadedScope is not null)
                {
                    await cachedQuery.GetOrCreateAsync(
                        cacheKey,
                        QueryCachePolicyNames.ItemPage,
                        CreateTags(loadedScope),
                        _ => Task.FromResult(readModel),
                        token);
                }

                return loadedScope;
            },
            cancellationToken);

        if (scope is null)
        {
            return null;
        }

        return await cachedQuery.GetOrCreateAsync(
            cacheKey,
            QueryCachePolicyNames.ItemPage,
            CreateTags(scope),
            async token => (await LoadAsync(variantIdentifier, token)).ReadModel,
            cancellationToken);
    }

    private static string[] CreateTags(MarketplaceComparisonCacheScope scope) =>
        [CacheTags.Item(scope.ItemIdentifier), CacheTags.Prices(scope.GameIdentifier)];

    private async Task<(MarketplaceComparisonCacheScope? Scope, MarketplaceComparisonReadModel? ReadModel)> LoadAsync(
        int variantIdentifier,
        CancellationToken cancellationToken)
    {
        DateTime nowUtc = timeProvider.GetUtcNow().UtcDateTime;
        DateTime expiredBeforeUtc = nowUtc.AddMinutes(-freshnessOptions.ExpiredAfterMinutes);
        DateTime reportExpiredBeforeUtc = nowUtc.AddMinutes(-freshnessOptions.ReportExpiredAfterMinutes);

        var pricedSummaries =
            from summary in context.Set<MarketplaceListingSummary>().AsNoTracking()
            join marketplace in context.Set<Marketplace>().AsNoTracking() on summary.MarketplaceIdentifier equals marketplace.Identifier
            join currency in context.Set<Currency>().AsNoTracking() on marketplace.QuoteCurrencyIdentifier equals currency.Identifier
            where marketplace.IsDisplayed && summary.LowestPrice != null && summary.LastSeenAtUtc >= expiredBeforeUtc
                && (summary.ReportedAtUtc == null || summary.ReportedAtUtc >= reportExpiredBeforeUtc)
            select new { Summary = summary, Marketplace = marketplace, CurrencyCode = currency.Code };

        List<MarketplaceComparisonSourceRow> sourceRows = await (
            from variant in context.Set<ItemVariant>().AsNoTracking()
            where variant.Identifier == variantIdentifier
            join priced in pricedSummaries on variant.Identifier equals priced.Summary.VariantIdentifier into pricedGroup
            from priced in pricedGroup.DefaultIfEmpty()
            select new MarketplaceComparisonSourceRow
            {
                ItemIdentifier = variant.ItemIdentifier,
                GameIdentifier = variant.GameIdentifier,
                MarketplaceIdentifier = (short?)priced!.Marketplace.Identifier,
                MarketplaceConnectorName = priced!.Marketplace.ConnectorName,
                MarketplaceName = priced!.Marketplace.Name,
                MarketplaceSlug = priced!.Marketplace.Slug,
                MarketplaceType = (MarketplaceType?)priced!.Marketplace.MarketplaceType,
                MarketplaceSortOrder = (short?)priced!.Marketplace.SortOrder,
                CurrencyCode = priced!.CurrencyCode,
                LowestPrice = priced!.Summary.LowestPrice,
                Quantity = priced!.Summary.Quantity,
                HighestBuyOrderPrice = priced!.Summary.HighestBuyOrderPrice,
                ListingUrl = priced!.Summary.ListingUrl,
                LastSeenAtUtc = (DateTime?)priced!.Summary.LastSeenAtUtc,
                ReportedAtUtc = priced!.Summary.ReportedAtUtc,
                SalesCountLast24Hours = priced!.Summary.SalesCountLast24Hours,
            })
            .ToListAsync(cancellationToken);

        if (sourceRows.Count == 0)
        {
            return (null, null);
        }

        var scope = new MarketplaceComparisonCacheScope(sourceRows[0].ItemIdentifier, sourceRows[0].GameIdentifier);
        PriceFreshnessRule freshnessRule = freshnessOptions.ToRule();

        var rows = sourceRows
            .Where(sourceRow => sourceRow.MarketplaceIdentifier is not null && sourceRow.LowestPrice is not null && sourceRow.LastSeenAtUtc is not null)
            .Select(sourceRow => (SourceRow: sourceRow, Freshness: freshnessRule.Classify(DateTime.SpecifyKind(sourceRow.LastSeenAtUtc!.Value, DateTimeKind.Utc), nowUtc)))
            .Where(candidate => candidate.Freshness != PriceFreshness.Expired)
            .Select(candidate => CreateRow(candidate.SourceRow, candidate.Freshness))
            .ToList();

        var ordered = rows
            // Without a confirmed buyer fee the listed ask is the only known price, so it takes the place of the total.
            .OrderBy(row => (row.Row.TotalBuyerPrice ?? row.Row.ListedAsk).Amount)
            .ThenByDescending(row => row.Row.ListedAsk.ObservedAtUtc)
            .ThenBy(row => row.SortOrder)
            .Select(row => row.Row)
            .ToList();

        return (scope, new MarketplaceComparisonReadModel(variantIdentifier, ordered));
    }

    private (MarketplaceComparisonRowReadModel Row, short SortOrder) CreateRow(MarketplaceComparisonSourceRow sourceRow, PriceFreshness freshness)
    {
        string connectorName = sourceRow.MarketplaceConnectorName!;
        string marketplaceName = sourceRow.MarketplaceName!;
        string marketplaceSlug = sourceRow.MarketplaceSlug!;
        string currencyCode = sourceRow.CurrencyCode!;
        DateTime observedAtUtc = DateTime.SpecifyKind(sourceRow.LastSeenAtUtc!.Value, DateTimeKind.Utc);
        decimal listedAsk = sourceRow.LowestPrice!.Value;

        MarketplaceFeeSettings feeSettings = feeScheduleProvider.Get(connectorName);
        long listedAskCents = ToCents(listedAsk);
        long? totalBuyerPriceCents = SellerProceedsCalculator.TotalBuyerPriceCents(listedAskCents, feeSettings.Schedule);
        long? sellerProceedsCents = SellerProceedsCalculator.SellerProceedsCents(listedAskCents, feeSettings.Schedule, SteamMarketFeeRates.Default);

        PriceReadModel CreatePrice(decimal amount) => new(amount, currencyCode, marketplaceName, marketplaceSlug, observedAtUtc);

        var row = new MarketplaceComparisonRowReadModel(
            sourceRow.MarketplaceIdentifier!.Value,
            connectorName,
            marketplaceName,
            marketplaceSlug,
            sourceRow.MarketplaceType!.Value,
            CreatePrice(listedAsk),
            feeSettings.Schedule.BuyerFeePercent,
            totalBuyerPriceCents is { } totalCents ? CreatePrice(FromCents(totalCents)) : null,
            sourceRow.Quantity,
            sourceRow.HighestBuyOrderPrice is { } highestBuyOrderPrice ? CreatePrice(highestBuyOrderPrice) : null,
            sellerProceedsCents is { } proceedsCents ? CreatePrice(FromCents(proceedsCents)) : null,
            feeSettings.IsConfirmed,
            sourceRow.ListingUrl,
            freshness,
            sourceRow.ReportedAtUtc is { } reportedAtUtc ? DateTime.SpecifyKind(reportedAtUtc, DateTimeKind.Utc) : null,
            sourceRow.SalesCountLast24Hours);

        return (row, sourceRow.MarketplaceSortOrder!.Value);
    }

    private static long ToCents(decimal amount) =>
        (long)decimal.Round(amount * CentsPerUnit, 0, MidpointRounding.AwayFromZero);

    private static decimal FromCents(long cents) => cents / CentsPerUnit;
}
