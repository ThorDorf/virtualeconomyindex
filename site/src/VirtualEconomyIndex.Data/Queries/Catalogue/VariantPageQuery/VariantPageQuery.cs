#pragma warning disable IDE0130 // The namespace is the project name plus the area folder (conventions of workstream DAT).
using System.Globalization;
using Microsoft.EntityFrameworkCore;
using VirtualEconomyIndex.Data.Context;
using VirtualEconomyIndex.Data.Queries.Pricing;
using VirtualEconomyIndex.Domain.Catalogue;
using VirtualEconomyIndex.Domain.Pricing;
using VirtualEconomyIndex.Domain.Site;

namespace VirtualEconomyIndex.Data.Queries.Catalogue;

/// <summary>
/// Reads the variant page in at most 4 statements of its own: the identifiers (cached on their own, so the read model can be
/// cached with the tags <c>item:{itemIdentifier}</c> and <c>prices:{gameIdentifier}</c>; the variant by
/// <c>uq_item_variants_item_identifier_slug</c>), the variant with its game, item, page state and reference price, and the
/// four period statistics in one statement over <c>reference_price_daily</c> (primary key) with conditional aggregation.
/// The marketplace rows come from <see cref="IMarketplaceComparisonQuery"/>.
/// </summary>
internal sealed class VariantPageQuery(
    VirtualEconomyIndexDbContext context,
    ICachedQuery cachedQuery,
    TimeProvider timeProvider,
    IMarketplaceComparisonQuery marketplaceComparisonQuery) : IVariantPageQuery
{
    /// <summary>The periods of the statistics, in days (product specification section 3.5).</summary>
    internal static readonly int[] StatisticsPeriodDays = [7, 30, 90, 365];

    private const string CacheKeyPrefix = "VariantPage";
    private const string IdentifiersCacheKeyPrefix = "VariantPageIdentifiers";
    private const int PercentageDecimals = 4;
    private const string PeriodsPlaceholder = "@periods";

    // {0} is today's date, {1} the variant identifier; the periods are integers of StatisticsPeriodDays, never user input.
    private const string StatisticsSql = """
        SELECT period.days AS Days,
            MAX(CASE WHEN daily.price_date > DATE_SUB({0}, INTERVAL period.days DAY) THEN daily.close_price END) AS High,
            MIN(CASE WHEN daily.price_date > DATE_SUB({0}, INTERVAL period.days DAY) THEN daily.close_price END) AS Low,
            AVG(CASE WHEN daily.price_date > DATE_SUB({0}, INTERVAL period.days DAY) THEN daily.close_price END) AS Average,
            MAX(CASE WHEN daily.price_date = DATE_SUB({0}, INTERVAL period.days DAY) THEN daily.close_price END) AS StartClose,
            MAX(CASE WHEN daily.price_date = {0} THEN daily.close_price END) AS EndClose,
            COUNT(CASE WHEN daily.price_date = DATE_SUB({0}, INTERVAL period.days DAY) THEN 1 END) AS StartRowCount
        FROM (@periods) AS period
        LEFT JOIN reference_price_daily AS daily
            ON daily.variant_identifier = {1}
            AND daily.price_date >= DATE_SUB({0}, INTERVAL period.days DAY)
            AND daily.price_date <= {0}
        GROUP BY period.days
        ORDER BY period.days
        """;

    private static readonly string ReferenceCurrencyCode = CurrencyCode.UnitedStatesDollar.Value;

    public async Task<VariantPageReadModel?> GetAsync(
        string gameSlug,
        string itemSlug,
        string variantSlug,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(gameSlug);
        ArgumentNullException.ThrowIfNull(itemSlug);
        ArgumentNullException.ThrowIfNull(variantSlug);

        var identifiers = await cachedQuery.GetOrCreateAsync(
            $"{IdentifiersCacheKeyPrefix}:{gameSlug}:{itemSlug}:{variantSlug}",
            QueryCachePolicyNames.ItemPage,
            [],
            token => ReadIdentifiersAsync(gameSlug, itemSlug, variantSlug, token),
            cancellationToken);

        if (identifiers is null)
        {
            return null;
        }

        return await cachedQuery.GetOrCreateAsync(
            $"{CacheKeyPrefix}:{gameSlug}:{itemSlug}:{variantSlug}",
            QueryCachePolicyNames.ItemPage,
            [CacheTags.Item(identifiers.ItemIdentifier), CacheTags.Prices(identifiers.GameIdentifier)],
            token => ReadAsync(identifiers.VariantIdentifier, token),
            cancellationToken);
    }

    private async Task<VariantPageIdentifiers?> ReadIdentifiersAsync(
        string gameSlug,
        string itemSlug,
        string variantSlug,
        CancellationToken cancellationToken)
    {
        return await (
                from variant in context.Set<ItemVariant>().AsNoTracking()
                join item in context.Set<Item>().AsNoTracking() on variant.ItemIdentifier equals item.Identifier
                join game in context.Set<Game>().AsNoTracking() on item.GameIdentifier equals game.Identifier
                where game.Slug == gameSlug && item.Slug == itemSlug && variant.Slug == variantSlug
                select new VariantPageIdentifiers(variant.Identifier, item.Identifier, item.GameIdentifier))
            .FirstOrDefaultAsync(cancellationToken);
    }

    private async Task<VariantPageReadModel?> ReadAsync(int variantIdentifier, CancellationToken cancellationToken)
    {
        var header = await ReadHeaderAsync(variantIdentifier, cancellationToken);
        if (header is null)
        {
            return null;
        }

        var statistics = await ReadStatisticsAsync(variantIdentifier, cancellationToken);
        var comparison = await marketplaceComparisonQuery.GetAsync(variantIdentifier, cancellationToken);

        PriceReadModel? referencePrice = header is { ReferencePrice: { } amount, CalculatedAtUtc: { } calculatedAtUtc }
            ? new PriceReadModel(amount, ReferenceCurrencyCode, null, null, DateTime.SpecifyKind(calculatedAtUtc, DateTimeKind.Utc))
            : null;

        return new VariantPageReadModel(
            new VariantPageGameReadModel(header.GameIdentifier, header.GameSlug, header.GameName, header.GameShortName),
            new VariantPageItemReadModel(
                header.ItemIdentifier,
                header.ItemName,
                header.ItemSlug,
                header.ImageSourceUrl,
                header.ImageFileName),
            new VariantPageVariantReadModel(
                header.VariantIdentifier,
                header.VariantSlug,
                header.VariantLabel,
                header.AttributesJson,
                header.MarketHashName),
            header.IndexState ?? IndexState.Hidden,
            referencePrice,
            header.SpreadPercent,
            header.LiquidityScore,
            header.ChangePercent24Hours,
            header.ChangePercent7Days,
            header.ChangePercent30Days,
            comparison?.Rows ?? [],
            statistics);
    }

    private async Task<VariantPageHeaderRow?> ReadHeaderAsync(int variantIdentifier, CancellationToken cancellationToken)
    {
        return await (
                from variant in context.Set<ItemVariant>().AsNoTracking()
                where variant.Identifier == variantIdentifier
                join referencePrice in context.Set<ReferencePrice>().AsNoTracking()
                    on variant.Identifier equals referencePrice.VariantIdentifier into referencePrices
                from referencePrice in referencePrices.DefaultIfEmpty()
                select new VariantPageHeaderRow
                {
                    GameIdentifier = variant.Item!.Game!.Identifier,
                    GameSlug = variant.Item.Game.Slug,
                    GameName = variant.Item.Game.Name,
                    GameShortName = variant.Item.Game.ShortName,
                    ItemIdentifier = variant.Item.Identifier,
                    ItemName = variant.Item.Name,
                    ItemSlug = variant.Item.Slug,
                    ImageSourceUrl = variant.Item.ImageSourceUrl,
                    ImageFileName = variant.Item.ImageFileName,
                    VariantIdentifier = variant.Identifier,
                    VariantSlug = variant.Slug,
                    VariantLabel = variant.Label,
                    AttributesJson = variant.AttributesJson,
                    MarketHashName = variant.MarketHashName,
                    IndexState = context.Set<PageIndexState>()
                        .Where(state => state.PageType == PageType.Variant && state.EntityIdentifier == variant.Identifier)
                        .Select(state => (IndexState?)state.State)
                        .FirstOrDefault(),
                    ReferencePrice = referencePrice!.Price,
                    CalculatedAtUtc = (DateTime?)referencePrice.CalculatedAtUtc,
                    SpreadPercent = referencePrice.SpreadPercent,
                    LiquidityScore = (int?)referencePrice.LiquidityScore,
                    ChangePercent24Hours = referencePrice.ChangePercent24Hours,
                    ChangePercent7Days = referencePrice.ChangePercent7Days,
                    ChangePercent30Days = referencePrice.ChangePercent30Days,
                })
            .FirstOrDefaultAsync(cancellationToken);
    }

    /// <summary>
    /// One statement: every period is a row of a derived table joined to the daily rows of the variant (primary key prefix
    /// <c>variant_identifier</c>, range on <c>price_date</c>); conditional aggregation picks the closes of each period.
    /// </summary>
    private async Task<IReadOnlyList<VariantPageStatisticsReadModel>> ReadStatisticsAsync(int variantIdentifier, CancellationToken cancellationToken)
    {
        var today = timeProvider.GetUtcNow().UtcDateTime.Date;
        var periods = string.Join(
            " UNION ALL ",
            StatisticsPeriodDays.Select(days => string.Create(CultureInfo.InvariantCulture, $"SELECT CAST({days} AS SIGNED) AS days")));

        var rows = await context.Database.SqlQueryRaw<VariantPageStatisticsRow>(
                StatisticsSql.Replace(PeriodsPlaceholder, periods, StringComparison.Ordinal),
                today,
                variantIdentifier)
            .ToListAsync(cancellationToken);

        return rows
            .Select(row => new VariantPageStatisticsReadModel(
                checked((int)row.Days),
                row.High,
                row.Low,
                row.Average is { } average ? Math.Round(average, PercentageDecimals, MidpointRounding.AwayFromZero) : null,
                PercentageChange.Between(row.EndClose, row.StartClose)?.Percent,
                row.StartRowCount > 0))
            .ToList();
    }
}
