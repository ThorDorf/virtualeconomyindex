#pragma warning disable IDE0130 // The namespace is the project name plus the area folder (conventions of workstream DAT).
using Microsoft.EntityFrameworkCore;
using VirtualEconomyIndex.Data.Context;
using VirtualEconomyIndex.Domain.Catalogue;
using VirtualEconomyIndex.Domain.Indexes;
using VirtualEconomyIndex.Domain.Pricing;

namespace VirtualEconomyIndex.Data.Queries.Indexes;

/// <summary>
/// Reads the list in three statements: the live indexes with their game, the final daily values of the last 90 days of all of
/// them by the primary key of <c>index_values</c>, and their current constituents.
/// </summary>
internal sealed class IndexListQuery : IIndexListQuery
{
    private const string CacheKey = "IndexList";
    private const int SparklineDayCount = 90;
    private const int ShownConstituentCount = 12;
    private const int WeekDayCount = 7;
    private const int MonthDayCount = 30;
    private const int ChangeDecimals = 4;
    private const decimal PercentFactor = 100m;

    private readonly VirtualEconomyIndexDbContext context;
    private readonly ICachedQuery cachedQuery;
    private readonly TimeProvider timeProvider;

    public IndexListQuery(VirtualEconomyIndexDbContext context, ICachedQuery cachedQuery, TimeProvider timeProvider)
    {
        this.context = context ?? throw new ArgumentNullException(nameof(context));
        this.cachedQuery = cachedQuery ?? throw new ArgumentNullException(nameof(cachedQuery));
        this.timeProvider = timeProvider ?? throw new ArgumentNullException(nameof(timeProvider));
    }

    public async Task<IndexListReadModel> GetAsync(CancellationToken cancellationToken)
    {
        IndexListReadModel? loaded = null;

        // The untagged scope entry caches the index identifiers; on a miss its factory also stores the list under their
        // tags, so a cold call still runs three statements.
        IndexListTagScope? scope = await cachedQuery.GetOrCreateAsync(
            $"{CacheKey}:Scope",
            QueryCachePolicyNames.Index,
            [],
            async token =>
            {
                loaded = await LoadAsync(token);
                var created = new IndexListTagScope(loaded.Indexes.Select(entry => entry.Identifier).ToArray());
                await cachedQuery.GetOrCreateAsync(CacheKey, QueryCachePolicyNames.Index, CreateTags(created), _ => Task.FromResult<IndexListReadModel?>(loaded), token);
                return created;
            },
            cancellationToken);

        IndexListReadModel? readModel = await cachedQuery.GetOrCreateAsync(
            CacheKey,
            QueryCachePolicyNames.Index,
            CreateTags(scope!),
            async token => await LoadAsync(token),
            cancellationToken);

        return readModel ?? new IndexListReadModel([]);
    }

    private static string[] CreateTags(IndexListTagScope scope) =>
        scope.IndexIdentifiers.Select(CacheTags.Index).ToArray();

    private static decimal? ChangePercent(decimal? current, decimal? earlier) =>
        current is { } now && earlier is { } before && before != 0m
            ? Math.Round((now - before) / before * PercentFactor, ChangeDecimals, MidpointRounding.AwayFromZero)
            : null;

    private async Task<IndexListReadModel> LoadAsync(CancellationToken cancellationToken)
    {
        List<IndexListQuerySourceRow> indexes = await context.Set<MarketIndex>()
            .AsNoTracking()
            .Where(index => index.Status == IndexStatus.Live)
            .OrderBy(index => index.Identifier)
            .Select(index => new IndexListQuerySourceRow(
                index.Identifier,
                index.Slug,
                index.Name,
                context.Set<Game>()
                    .Where(game => game.Identifier == index.GameIdentifier)
                    .Select(game => game.Slug)
                    .FirstOrDefault(),
                index.CurrentValue,
                index.CurrentValueAtUtc,
                index.PreviousCloseValue,
                context.Set<Game>()
                    .Where(game => game.Identifier == index.GameIdentifier)
                    .Select(game => game.Name)
                    .FirstOrDefault(),
                (from game in context.Set<Game>()
                 join currency in context.Set<Currency>() on game.NativeCurrencyIdentifier equals currency.Identifier
                 where game.Identifier == index.GameIdentifier
                 select currency.Code).FirstOrDefault(),
                index.Divisor))
            .ToListAsync(cancellationToken);

        if (indexes.Count == 0)
        {
            return new IndexListReadModel([]);
        }

        DateTime todayUtc = timeProvider.GetUtcNow().UtcDateTime.Date;
        DateTime firstDayUtc = todayUtc.AddDays(-SparklineDayCount);
        List<short> identifiers = indexes.Select(index => index.Identifier).ToList();

        List<IndexListQueryValueRow> values = await context.Set<IndexValue>()
            .AsNoTracking()
            .Where(value => identifiers.Contains(value.IndexIdentifier)
                && value.Granularity == IndexValueGranularity.Daily
                && value.PeriodStartUtc >= firstDayUtc
                && value.IsFinal)
            .OrderBy(value => value.IndexIdentifier)
            .ThenBy(value => value.PeriodStartUtc)
            .Select(value => new IndexListQueryValueRow(value.IndexIdentifier, value.PeriodStartUtc, value.Value))
            .ToListAsync(cancellationToken);

        var constituents = await (
                from constituent in context.Set<IndexConstituent>().AsNoTracking()
                join variant in context.Set<ItemVariant>().AsNoTracking() on constituent.VariantIdentifier equals variant.Identifier
                join item in context.Set<Item>().AsNoTracking() on variant.ItemIdentifier equals item.Identifier
                where identifiers.Contains(constituent.IndexIdentifier) && constituent.EffectiveToDate == null
                orderby constituent.IndexIdentifier, constituent.Position
                select new { constituent.IndexIdentifier, constituent.Units, item.SourceKey, item.ImageSourceUrl })
            .ToListAsync(cancellationToken);
        var constituentsByIndex = constituents.ToLookup(constituent => constituent.IndexIdentifier);

        ILookup<short, IndexListQueryValueRow> valuesByIndex = values.ToLookup(value => value.IndexIdentifier);

        var entries = indexes
            .Select(row =>
            {
                IndexListQueryValueRow[] series = valuesByIndex[row.Identifier].TakeLast(SparklineDayCount).ToArray();
                decimal? ValueOn(int daysBefore) =>
                    series.FirstOrDefault(value => value.PeriodStartUtc == todayUtc.AddDays(-daysBefore))?.Value;

                return new IndexListEntryReadModel(
                    row.Identifier,
                    row.Slug,
                    row.Name,
                    row.GameSlug,
                    row.CurrentValue,
                    row.CurrentValueAtUtc is { } at ? DateTime.SpecifyKind(at, DateTimeKind.Utc) : null,
                    row.PreviousCloseValue,
                    ChangePercent(row.CurrentValue, row.PreviousCloseValue),
                    ChangePercent(row.CurrentValue, ValueOn(WeekDayCount)),
                    ChangePercent(row.CurrentValue, ValueOn(MonthDayCount)),
                    series.Select(value => new SparklinePointReadModel(DateOnly.FromDateTime(value.PeriodStartUtc), value.Value)).ToList())
                {
                    GameName = row.GameName,
                    CurrencyCode = row.CurrencyCode,
                    Divisor = row.Divisor,
                    ConstituentCount = constituentsByIndex[row.Identifier].Count(),
                    Constituents = constituentsByIndex[row.Identifier]
                        .Where(constituent => !string.IsNullOrEmpty(constituent.ImageSourceUrl))
                        .Take(ShownConstituentCount)
                        .Select(constituent => new IndexListConstituentReadModel(constituent.SourceKey, constituent.Units, constituent.ImageSourceUrl!))
                        .ToList(),
                };
            })
            .ToList();

        return new IndexListReadModel(entries);
    }
}
