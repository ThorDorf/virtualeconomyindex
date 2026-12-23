#pragma warning disable IDE0130 // The namespace is the project name plus the area folder (conventions of workstream DAT).
using Microsoft.EntityFrameworkCore;
using VirtualEconomyIndex.Data.Context;
using VirtualEconomyIndex.Domain.Catalogue;
using VirtualEconomyIndex.Domain.Indexes;
using VirtualEconomyIndex.Domain.Pricing;
using VirtualEconomyIndex.Domain.Site;

namespace VirtualEconomyIndex.Data.Queries.Indexes;

/// <summary>
/// Reads the index page in at most 7 statements: the identifier of the live index (cached on its own so the page carries the
/// tag <c>index:{id}</c>), then the index with its page state, game slug and methodology path, the current constituents
/// (<c>ix_index_constituents_index_identifier_effective_to_date</c>) and their closes of 90 days ago, one aggregate statement over the final daily values of
/// <c>index_values</c>, the last final close and the other live indexes.
/// </summary>
internal sealed class IndexPageQuery(
    VirtualEconomyIndexDbContext context,
    ICachedQuery cachedQuery,
    TimeProvider timeProvider) : IIndexPageQuery
{
    internal const int ChangeDecimals = 4;

    private const string CacheKeyPrefix = "IndexPage";
    private const string DraftCacheKeySuffix = ":including-draft";
    private const string ScopeCacheKeyPrefix = "IndexPageScope";
    private const string RelatedEntityTypeName = "Index";
    private const int SevenDays = 7;
    private const int ThirtyDays = 30;
    private const int NinetyDays = 90;
    private const int OneYearDays = 365;
    private const decimal Hundred = 100m;

    private static readonly string[] NoTags = [];
    private static readonly string ReferenceCurrencyCode = CurrencyCode.UnitedStatesDollar.Value;

    public Task<IndexPageReadModel?> GetAsync(string indexSlug, CancellationToken cancellationToken) =>
        GetAsync(indexSlug, [IndexStatus.Live], string.Empty, cancellationToken);

    public Task<IndexPageReadModel?> GetIncludingDraftAsync(string indexSlug, CancellationToken cancellationToken) =>
        GetAsync(indexSlug, [IndexStatus.Live, IndexStatus.Draft], DraftCacheKeySuffix, cancellationToken);

    private async Task<IndexPageReadModel?> GetAsync(string indexSlug, IndexStatus[] statuses, string cacheKeySuffix, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(indexSlug);

        IndexPageCacheScope? scope = await cachedQuery.GetOrCreateAsync(
            $"{ScopeCacheKeyPrefix}:{indexSlug}{cacheKeySuffix}",
            QueryCachePolicyNames.Index,
            NoTags,
            async token =>
            {
                short? identifier = await context.Set<MarketIndex>()
                    .AsNoTracking()
                    .Where(index => index.Slug == indexSlug && statuses.Contains(index.Status))
                    .Select(index => (short?)index.Identifier)
                    .FirstOrDefaultAsync(token);
                return identifier is { } found ? new IndexPageCacheScope(found) : null;
            },
            cancellationToken);

        if (scope is null)
        {
            return null;
        }

        return await cachedQuery.GetOrCreateAsync(
            $"{CacheKeyPrefix}:{indexSlug}{cacheKeySuffix}",
            QueryCachePolicyNames.Index,
            [CacheTags.Index(scope.IndexIdentifier)],
            token => ReadAsync(scope.IndexIdentifier, statuses, token),
            cancellationToken);
    }

    private static DateTime AsUtc(DateTime value) => DateTime.SpecifyKind(value, DateTimeKind.Utc);

    private static decimal? ChangePercent(decimal? current, decimal? baseline) =>
        current is { } now && baseline is { } before && before != 0m
            ? decimal.Round((now - before) / before * Hundred, ChangeDecimals, MidpointRounding.AwayFromZero)
            : null;

    private async Task<IndexPageReadModel?> ReadAsync(short indexIdentifier, IndexStatus[] statuses, CancellationToken cancellationToken)
    {
        // The provider cannot read a DATE column into DateOnly in a projection, so a date arrives as three numbers.
        var header = await context.Set<MarketIndex>()
            .AsNoTracking()
            .Where(index => index.Identifier == indexIdentifier && statuses.Contains(index.Status))
            .Select(index => new
            {
                index.Identifier,
                index.Slug,
                index.Name,
                index.BaseValue,
                BaseYear = index.BaseDate.Year,
                BaseMonth = index.BaseDate.Month,
                BaseDay = index.BaseDate.Day,
                index.CurrentValue,
                index.CurrentValueAtUtc,
                index.PreviousCloseValue,
                GameSlug = context.Set<Game>()
                    .Where(game => game.Identifier == index.GameIdentifier)
                    .Select(game => game.Slug)
                    .FirstOrDefault(),
                GameName = context.Set<Game>()
                    .Where(game => game.Identifier == index.GameIdentifier)
                    .Select(game => game.Name)
                    .FirstOrDefault(),
                index.Divisor,
                NativeCurrencyCode = (from game in context.Set<Game>()
                                      join currency in context.Set<Currency>() on game.NativeCurrencyIdentifier equals currency.Identifier
                                      where game.Identifier == index.GameIdentifier
                                      select currency.Code).FirstOrDefault(),
                IndexState = context.Set<PageIndexState>()
                    .Where(state => state.PageType == PageType.Index && state.EntityIdentifier == index.Identifier)
                    .Select(state => (IndexState?)state.State)
                    .FirstOrDefault(),
                MethodologyPath = context.Set<ContentPage>()
                    .Where(page => page.ContentType == ContentType.Methodology
                        && page.RelatedEntityType == RelatedEntityTypeName
                        && page.RelatedEntityIdentifier == (int?)index.Identifier
                        && !page.IsDraft)
                    .OrderByDescending(page => page.UpdatedOn)
                    .ThenBy(page => page.Identifier)
                    .Select(page => page.UrlPath)
                    .FirstOrDefault(),
            })
            .FirstOrDefaultAsync(cancellationToken);

        if (header is null)
        {
            return null;
        }

        var constituentRows = await (
                from constituent in context.Set<IndexConstituent>().AsNoTracking()
                join variant in context.Set<ItemVariant>().AsNoTracking() on constituent.VariantIdentifier equals variant.Identifier
                join item in context.Set<Item>().AsNoTracking() on variant.ItemIdentifier equals item.Identifier
                from referencePrice in context.Set<ReferencePrice>().AsNoTracking()
                    .Where(candidate => candidate.VariantIdentifier == variant.Identifier)
                    .DefaultIfEmpty()
                from itemPage in context.Set<PageIndexState>().AsNoTracking()
                    .Where(state => state.PageType == PageType.Item && state.EntityIdentifier == item.Identifier && state.State != IndexState.Hidden)
                    .DefaultIfEmpty()
                from container in context.Set<Container>().AsNoTracking()
                    .Where(candidate => candidate.ItemIdentifier == item.Identifier)
                    .DefaultIfEmpty()
                from containerPage in context.Set<PageIndexState>().AsNoTracking()
                    .Where(state => state.PageType == PageType.Container && state.EntityIdentifier == container.Identifier && state.State != IndexState.Hidden)
                    .DefaultIfEmpty()
                where constituent.IndexIdentifier == indexIdentifier && constituent.EffectiveToDate == null
                orderby constituent.Position, variant.Identifier
                select new
                {
                    constituent.Position,
                    constituent.VariantIdentifier,
                    ItemName = item.Name,
                    ItemSlug = item.Slug,
                    item.ImageSourceUrl,
                    item.SourceKey,
                    constituent.Units,
                    VariantLabel = variant.Label,
                    VariantSlug = variant.Slug,
                    constituent.Weight,
                    constituent.EffectiveFromDate.Year,
                    constituent.EffectiveFromDate.Month,
                    constituent.EffectiveFromDate.Day,
                    Price = (decimal?)referencePrice.Price,
                    CalculatedAtUtc = (DateTime?)referencePrice.CalculatedAtUtc,
                    Change24Hours = referencePrice.ChangePercent24Hours,
                    PagePath = containerPage.UrlPath ?? itemPage.UrlPath,
                })
            .ToListAsync(cancellationToken);

        DateOnly ninetyDaysAgo = DateOnly.FromDateTime(timeProvider.GetUtcNow().UtcDateTime).AddDays(-NinetyDays);
        List<int> variantIdentifiers = constituentRows.Select(row => row.VariantIdentifier).ToList();
        Dictionary<int, decimal?> earlierCloses = await context.Set<ReferencePriceDaily>()
            .AsNoTracking()
            .Where(daily => variantIdentifiers.Contains(daily.VariantIdentifier) && daily.PriceDate == ninetyDaysAgo)
            .Select(daily => new { daily.VariantIdentifier, daily.ClosePrice })
            .ToDictionaryAsync(daily => daily.VariantIdentifier, daily => daily.ClosePrice, cancellationToken);

        IndexPageStatisticsRow statistics = await ReadStatisticsAsync(indexIdentifier, cancellationToken);

        var lastClose = await context.Set<IndexValue>()
            .AsNoTracking()
            .Where(value => value.IndexIdentifier == indexIdentifier && value.Granularity == IndexValueGranularity.Daily && value.IsFinal)
            .OrderByDescending(value => value.PeriodStartUtc)
            .Select(value => new { value.Value, value.PeriodStartUtc })
            .FirstOrDefaultAsync(cancellationToken);

        IReadOnlyList<IndexPageOtherIndexReadModel> otherIndexes = await context.Set<MarketIndex>()
            .AsNoTracking()
            .Where(index => index.Status == IndexStatus.Live && index.Identifier != indexIdentifier)
            .OrderBy(index => index.Name)
            .ThenBy(index => index.Identifier)
            .Select(index => new IndexPageOtherIndexReadModel(index.Slug, index.Name))
            .ToListAsync(cancellationToken);

        List<IndexPageConstituentReadModel> constituents = constituentRows
            .Select(row => new IndexPageConstituentReadModel(
                row.Position,
                row.VariantIdentifier,
                row.ItemName,
                row.ItemSlug,
                row.VariantLabel,
                row.VariantSlug,
                row.Weight,
                row is { Price: { } amount, CalculatedAtUtc: { } calculatedAtUtc }
                    ? new PriceReadModel(amount, header.NativeCurrencyCode ?? ReferenceCurrencyCode, null, null, AsUtc(calculatedAtUtc))
                    : null,
                row.Change24Hours)
            {
                PagePath = row.PagePath,
                ImageSourceUrl = row.ImageSourceUrl,
                PriceNinetyDaysAgo = earlierCloses.GetValueOrDefault(row.VariantIdentifier),
                SourceKey = row.SourceKey,
                Units = row.Units,
            })
            .ToList();

        DateOnly? lastRebalanceDate = constituentRows.Count == 0
            ? null
            : constituentRows.Max(row => new DateOnly(row.Year, row.Month, row.Day));

        return new IndexPageReadModel(
            new IndexPageIndexReadModel(
                header.Identifier,
                header.Slug,
                header.Name,
                header.GameSlug,
                header.BaseValue,
                new DateOnly(header.BaseYear, header.BaseMonth, header.BaseDay),
                header.CurrentValue,
                header.CurrentValueAtUtc is { } valueAtUtc ? AsUtc(valueAtUtc) : null,
                header.PreviousCloseValue)
            {
                GameName = header.GameName,
                CurrencyCode = header.NativeCurrencyCode ?? ReferenceCurrencyCode,
                Divisor = header.Divisor,
            },
            header.IndexState ?? IndexState.Hidden,
            constituents,
            new IndexPageStatisticsReadModel(
                ChangePercent(header.CurrentValue, statistics.ValueSevenDaysAgo),
                ChangePercent(header.CurrentValue, statistics.ValueThirtyDaysAgo),
                ChangePercent(header.CurrentValue, statistics.ValueOneYearAgo),
                statistics.HighestValue,
                statistics.HighestAtUtc is { } highestAtUtc ? DateOnly.FromDateTime(highestAtUtc) : null,
                statistics.LowestValue,
                statistics.LowestAtUtc is { } lowestAtUtc ? DateOnly.FromDateTime(lowestAtUtc) : null,
                constituents.Count,
                lastRebalanceDate,
                statistics.DailyCloseCount),
            lastClose is null ? null : new IndexPageCloseReadModel(lastClose.Value, DateOnly.FromDateTime(lastClose.PeriodStartUtc)),
            header.MethodologyPath,
            otherIndexes);
    }

    private async Task<IndexPageStatisticsRow> ReadStatisticsAsync(short indexIdentifier, CancellationToken cancellationToken)
    {
        DateTime today = timeProvider.GetUtcNow().UtcDateTime.Date;
        DateTime sevenDaysAgo = today.AddDays(-SevenDays);
        DateTime thirtyDaysAgo = today.AddDays(-ThirtyDays);
        DateTime oneYearAgo = today.AddDays(-OneYearDays);
        string daily = IndexValueGranularity.Daily.ToString();

        List<IndexPageStatisticsRow> rows = await context.Database
            .SqlQuery<IndexPageStatisticsRow>($"""
                SELECT
                    COUNT(*) AS DailyCloseCount,
                    MAX(`value`) AS HighestValue,
                    (SELECT highest.period_start_utc FROM index_values highest
                        WHERE highest.index_identifier = {indexIdentifier} AND highest.granularity = {daily} AND highest.is_final = 1
                        ORDER BY highest.`value` DESC, highest.period_start_utc ASC LIMIT 1) AS HighestAtUtc,
                    MIN(`value`) AS LowestValue,
                    (SELECT lowest.period_start_utc FROM index_values lowest
                        WHERE lowest.index_identifier = {indexIdentifier} AND lowest.granularity = {daily} AND lowest.is_final = 1
                        ORDER BY lowest.`value` ASC, lowest.period_start_utc ASC LIMIT 1) AS LowestAtUtc,
                    MAX(CASE WHEN period_start_utc = {sevenDaysAgo} THEN `value` END) AS ValueSevenDaysAgo,
                    MAX(CASE WHEN period_start_utc = {thirtyDaysAgo} THEN `value` END) AS ValueThirtyDaysAgo,
                    MAX(CASE WHEN period_start_utc = {oneYearAgo} THEN `value` END) AS ValueOneYearAgo
                FROM index_values
                WHERE index_identifier = {indexIdentifier} AND granularity = {daily} AND is_final = 1
                """)
            .ToListAsync(cancellationToken);

        return rows[0];
    }
}
