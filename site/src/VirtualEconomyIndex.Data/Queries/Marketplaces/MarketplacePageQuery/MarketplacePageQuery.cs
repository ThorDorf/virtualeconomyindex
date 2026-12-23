#pragma warning disable IDE0130 // The namespace is the project name plus the area folder (conventions of workstream DAT).
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Data.Context;
using VirtualEconomyIndex.Data.Fees;
using VirtualEconomyIndex.Domain.Catalogue;
using VirtualEconomyIndex.Domain.Pricing;
using VirtualEconomyIndex.Domain.Site;

namespace VirtualEconomyIndex.Data.Queries.Marketplaces;

/// <summary>
/// Reads the marketplace profile in at most 6 statements: the identifier of the slug (cached on its own so the page carries
/// the tag <c>marketplace:{id}</c>; unique key <c>uq_marketplaces_slug</c>), then the marketplace with its index state and
/// share of cheapest prices, the coverage per game (<c>ix_marketplace_listing_summaries_marketplace_last_seen</c>), the
/// cheapest items, the profile content page and the other marketplaces.
/// </summary>
internal sealed class MarketplacePageQuery : IMarketplacePageQuery
{
    internal const int CheapestItemCount = 20;
    internal const int MinimumCheapestItemLiquidityScore = 50;

    /// <summary>Below this price one cent is a large percentage, so the largest savings would all be items worth cents.</summary>
    internal const decimal MinimumCheapestItemPrice = 1m;

    internal const int PercentDecimals = 4;

    private const string CacheKeyPrefix = "MarketplacePage";
    private const string ScopeCacheKeyPrefix = "MarketplacePageScope";
    private const string RelatedEntityTypeName = "Marketplace";
    private const decimal Hundred = 100m;

    private static readonly string[] NoTags = [];

    private readonly VirtualEconomyIndexDbContext context;
    private readonly ICachedQuery cachedQuery;
    private readonly TimeProvider timeProvider;
    private readonly FreshnessOptions freshnessOptions;
    private readonly MarketplaceGapOptions gapOptions;
    private readonly IMarketplaceFeeScheduleProvider feeScheduleProvider;

    public MarketplacePageQuery(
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

    public async Task<MarketplacePageReadModel?> GetAsync(string marketplaceSlug, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(marketplaceSlug);

        MarketplacePageCacheScope? scope = await cachedQuery.GetOrCreateAsync(
            $"{ScopeCacheKeyPrefix}:{marketplaceSlug}",
            QueryCachePolicyNames.Marketplace,
            NoTags,
            async token =>
            {
                short? identifier = await context.Set<Marketplace>()
                    .AsNoTracking()
                    .Where(marketplace => marketplace.Slug == marketplaceSlug && marketplace.IsDisplayed && marketplace.MarketplaceType != MarketplaceType.InGameExchange && marketplace.MarketplaceType != MarketplaceType.PriceAggregator)
                    .Select(marketplace => (short?)marketplace.Identifier)
                    .FirstOrDefaultAsync(token);
                return identifier is { } found ? new MarketplacePageCacheScope(found) : null;
            },
            cancellationToken);

        if (scope is null)
        {
            return null;
        }

        return await cachedQuery.GetOrCreateAsync(
            $"{CacheKeyPrefix}:{marketplaceSlug}",
            QueryCachePolicyNames.Marketplace,
            [CacheTags.Marketplace(scope.MarketplaceIdentifier)],
            token => ReadAsync(scope.MarketplaceIdentifier, token),
            cancellationToken);
    }

    private async Task<MarketplacePageReadModel?> ReadAsync(short marketplaceIdentifier, CancellationToken cancellationToken)
    {
        DateTime nowUtc = timeProvider.GetUtcNow().UtcDateTime;
        DateTime currentAfterUtc = nowUtc.AddMinutes(-freshnessOptions.StaleAfterMinutes);

        IQueryable<int> comparedVariants = MainGameVariants.Identifiers(context);
        var header = await context.Set<Marketplace>()
            .AsNoTracking()
            .Where(marketplace => marketplace.Identifier == marketplaceIdentifier && marketplace.IsDisplayed)
            .Select(marketplace => new
            {
                marketplace.Identifier,
                marketplace.ConnectorName,
                marketplace.Name,
                marketplace.Slug,
                marketplace.WebsiteUrl,
                marketplace.MarketplaceType,
                marketplace.PermissionStatus,
                CurrencyCode = marketplace.QuoteCurrency!.Code,
                IndexState = context.Set<PageIndexState>()
                    .Where(state => state.PageType == PageType.Marketplace && state.EntityIdentifier == marketplace.Identifier)
                    .Select(state => (IndexState?)state.State)
                    .FirstOrDefault(),
                CheapestCount = context.Set<ReferencePrice>()
                    .Count(referencePrice => referencePrice.LowestMarketplaceIdentifier == marketplace.Identifier && comparedVariants.Contains(referencePrice.VariantIdentifier)),
                PricedCount = context.Set<ReferencePrice>().Count(referencePrice => referencePrice.Price != null && comparedVariants.Contains(referencePrice.VariantIdentifier)),
            })
            .FirstOrDefaultAsync(cancellationToken);

        if (header is null)
        {
            return null;
        }

        IReadOnlyList<MarketplacePageCoverageReadModel> coverage = await ReadCoverageAsync(marketplaceIdentifier, currentAfterUtc, cancellationToken);
        IReadOnlyList<MarketplacePageCheapestItemReadModel> cheapestItems = await ReadCheapestItemsAsync(
            marketplaceIdentifier,
            header.Name,
            header.Slug,
            header.CurrencyCode,
            currentAfterUtc,
            cancellationToken);
        MarketplacePageProfileContentReadModel? profileContent = await ReadProfileContentAsync(marketplaceIdentifier, cancellationToken);

        IReadOnlyList<MarketplacePageOtherMarketplaceReadModel> otherMarketplaces = await context.Set<Marketplace>()
            .AsNoTracking()
            .Where(marketplace => marketplace.IsDisplayed && marketplace.MarketplaceType != MarketplaceType.InGameExchange && marketplace.MarketplaceType != MarketplaceType.PriceAggregator && marketplace.Identifier != marketplaceIdentifier)
            .OrderBy(marketplace => marketplace.Name)
            .ThenBy(marketplace => marketplace.Identifier)
            .Select(marketplace => new MarketplacePageOtherMarketplaceReadModel(marketplace.Name, marketplace.Slug))
            .ToListAsync(cancellationToken);

        decimal cheapestShare = header.PricedCount == 0
            ? 0m
            : decimal.Round((decimal)header.CheapestCount / header.PricedCount, PercentDecimals, MidpointRounding.AwayFromZero);

        return new MarketplacePageReadModel(
            new MarketplacePageMarketplaceReadModel(
                header.Identifier,
                header.ConnectorName,
                header.Name,
                header.Slug,
                header.WebsiteUrl,
                header.MarketplaceType,
                header.PermissionStatus),
            header.IndexState ?? IndexState.Hidden,
            feeScheduleProvider.Get(header.ConnectorName),
            coverage,
            cheapestShare,
            [],
            cheapestItems,
            profileContent,
            otherMarketplaces);
    }

    private async Task<IReadOnlyList<MarketplacePageCoverageReadModel>> ReadCoverageAsync(
        short marketplaceIdentifier,
        DateTime currentAfterUtc,
        CancellationToken cancellationToken)
    {
        var rows = await (
                from summary in context.Set<MarketplaceListingSummary>().AsNoTracking()
                join variant in context.Set<ItemVariant>().AsNoTracking() on summary.VariantIdentifier equals variant.Identifier
                join game in context.Set<Game>().AsNoTracking() on variant.GameIdentifier equals game.Identifier
                where summary.MarketplaceIdentifier == marketplaceIdentifier
                    && summary.LastSeenAtUtc >= currentAfterUtc
                    && summary.LowestPrice != null
                    && game.IsReleased
                group summary by new { game.Identifier, game.Slug, game.Name } into gameGroup
                select new
                {
                    gameGroup.Key.Identifier,
                    gameGroup.Key.Slug,
                    gameGroup.Key.Name,
                    PricedVariantCount = gameGroup.Count(),
                    LastSeenAtUtc = gameGroup.Max(summary => summary.LastSeenAtUtc),
                    VariantCount = context.Set<ItemVariant>().Count(candidate => candidate.GameIdentifier == gameGroup.Key.Identifier),
                })
            .ToListAsync(cancellationToken);

        return rows
            .OrderBy(row => row.Name, StringComparer.Ordinal)
            .ThenBy(row => row.Identifier)
            .Select(row => new MarketplacePageCoverageReadModel(row.Slug, row.Name, row.PricedVariantCount, row.VariantCount)
            {
                LastSeenAtUtc = DateTime.SpecifyKind(row.LastSeenAtUtc, DateTimeKind.Utc),
            })
            .ToList();
    }

    private async Task<IReadOnlyList<MarketplacePageCheapestItemReadModel>> ReadCheapestItemsAsync(
        short marketplaceIdentifier,
        string marketplaceName,
        string marketplaceSlug,
        string currencyCode,
        DateTime currentAfterUtc,
        CancellationToken cancellationToken)
    {
        IQueryable<int> comparedVariants = MainGameVariants.Identifiers(context);
        decimal maximumFactor = gapOptions.MaximumFactorFromReferencePrice;
        var otherPrices =
            from other in context.Set<MarketplaceListingSummary>().AsNoTracking()
            join otherMarketplace in context.Set<Marketplace>().AsNoTracking() on other.MarketplaceIdentifier equals otherMarketplace.Identifier
            where otherMarketplace.IsDisplayed
                && other.MarketplaceIdentifier != marketplaceIdentifier
                && other.LowestPrice != null
                && other.LastSeenAtUtc >= currentAfterUtc
            select other;

        var rows = await (
                from summary in context.Set<MarketplaceListingSummary>().AsNoTracking()
                join variant in context.Set<ItemVariant>().AsNoTracking() on summary.VariantIdentifier equals variant.Identifier
                join item in context.Set<Item>().AsNoTracking() on variant.ItemIdentifier equals item.Identifier
                join referencePrice in context.Set<ReferencePrice>().AsNoTracking() on summary.VariantIdentifier equals referencePrice.VariantIdentifier
                let secondLowestPrice = otherPrices
                    .Where(other => other.VariantIdentifier == summary.VariantIdentifier)
                    .Min(other => other.LowestPrice)
                where summary.MarketplaceIdentifier == marketplaceIdentifier
                    && summary.LastSeenAtUtc >= currentAfterUtc
                    && summary.LowestPrice != null
                    && comparedVariants.Contains(summary.VariantIdentifier)
                    && secondLowestPrice != null
                    && summary.LowestPrice <= secondLowestPrice
                    && referencePrice.LiquidityScore >= MinimumCheapestItemLiquidityScore
                    && referencePrice.Price >= MinimumCheapestItemPrice
                    && summary.LowestPrice * maximumFactor >= referencePrice.Price
                    && secondLowestPrice <= referencePrice.Price * maximumFactor
                orderby (secondLowestPrice - summary.LowestPrice) / secondLowestPrice descending, variant.Identifier
                select new
                {
                    ItemName = item.Name,
                    ItemSlug = item.Slug,
                    item.ImageSourceUrl,
                    GameSlug = item.Game!.Slug,
                    VariantLabel = variant.Label,
                    VariantSlug = variant.Slug,
                    Price = summary.LowestPrice!.Value,
                    SecondLowestPrice = secondLowestPrice!.Value,
                    summary.LastSeenAtUtc,
                })
            .Take(CheapestItemCount)
            .ToListAsync(cancellationToken);

        return rows
            .Select(row => new MarketplacePageCheapestItemReadModel(
                row.ItemName,
                row.ItemSlug,
                row.VariantLabel,
                row.VariantSlug,
                CreatePrice(row.Price, currencyCode, marketplaceName, marketplaceSlug, row.LastSeenAtUtc),
                CreatePrice(row.SecondLowestPrice, currencyCode, null, null, row.LastSeenAtUtc),
                decimal.Round((row.SecondLowestPrice - row.Price) / row.SecondLowestPrice * Hundred, PercentDecimals, MidpointRounding.AwayFromZero))
            {
                GameSlug = row.GameSlug,
                ImageSourceUrl = row.ImageSourceUrl,
            })
            .ToList();
    }

    private async Task<MarketplacePageProfileContentReadModel?> ReadProfileContentAsync(short marketplaceIdentifier, CancellationToken cancellationToken)
    {
        int relatedIdentifier = marketplaceIdentifier;
        // The provider cannot read a DATE column into DateOnly in a projection, so the date arrives as three numbers.
        var row = await context.Set<ContentPage>()
            .AsNoTracking()
            .Where(page => page.ContentType == ContentType.MarketplaceProfile
                && page.RelatedEntityType == RelatedEntityTypeName
                && page.RelatedEntityIdentifier == relatedIdentifier
                && !page.IsDraft)
            .OrderByDescending(page => page.UpdatedOn)
            .ThenBy(page => page.Identifier)
            .Select(page => new
            {
                page.Title,
                page.Description,
                page.SourcePath,
                page.UrlPath,
                UpdatedOnYear = page.UpdatedOn.Year,
                UpdatedOnMonth = page.UpdatedOn.Month,
                UpdatedOnDay = page.UpdatedOn.Day,
            })
            .FirstOrDefaultAsync(cancellationToken);

        return row is null
            ? null
            : new MarketplacePageProfileContentReadModel(
                row.Title,
                row.Description,
                row.SourcePath,
                row.UrlPath,
                new DateOnly(row.UpdatedOnYear, row.UpdatedOnMonth, row.UpdatedOnDay));
    }

    private static PriceReadModel CreatePrice(decimal amount, string currencyCode, string? marketplaceName, string? marketplaceSlug, DateTime observedAtUtc) =>
        new(amount, currencyCode, marketplaceName, marketplaceSlug, DateTime.SpecifyKind(observedAtUtc, DateTimeKind.Utc));
}
