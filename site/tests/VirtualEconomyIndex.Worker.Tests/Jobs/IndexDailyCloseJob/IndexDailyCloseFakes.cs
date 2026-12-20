using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.Time.Testing;
using VirtualEconomyIndex.Data.Writers;
using VirtualEconomyIndex.Domain.Indexes;
using VirtualEconomyIndex.Worker.CacheInvalidation;
using VirtualEconomyIndex.Worker.Jobs.DailyRollupJob;
using VirtualEconomyIndex.Worker.Jobs.IndexCalculationJob;
using VirtualEconomyIndex.Worker.Jobs.IndexCalculationJob.Contracts;
using VirtualEconomyIndex.Worker.Jobs.IndexDailyCloseJob;

namespace VirtualEconomyIndex.Worker.Tests.Jobs.IndexDailyCloseJob;

/// <summary>One <c>index_constituents</c> row kept by <see cref="FakeIndexDailyCloseStore"/>.</summary>
internal sealed class FakeConstituentRow
{
    public required short IndexIdentifier { get; init; }

    public required DateOnly EffectiveFromDate { get; init; }

    public required int VariantIdentifier { get; init; }

    public DateOnly? EffectiveToDate { get; set; }

    public decimal Units { get; set; }

    public decimal Weight { get; set; }

    public short Position { get; set; }
}

/// <summary>
/// An <see cref="IIndexDailyCloseStore"/> in memory with the semantics of the MySQL store: a final daily row is never changed, a
/// rebalance is skipped when rows from the next day exist. Prices are per variant for the closed day.
/// </summary>
internal sealed class FakeIndexDailyCloseStore : IIndexDailyCloseStore
{
    public Dictionary<short, CloseIndexRow> Indexes { get; } = [];

    public List<FakeConstituentRow> Constituents { get; } = [];

    /// <summary><c>reference_price_daily.close_price</c> of the closed day.</summary>
    public Dictionary<int, decimal> ClosePrices { get; } = [];

    /// <summary>The newest hourly reference price row before the end of the day: its start and whether it has a price.</summary>
    public Dictionary<int, (DateTime BucketStartUtc, bool HasPrice)> LastHourly { get; } = [];

    public Dictionary<(short Index, DateOnly Day), StoredDailyClose> DailyCloses { get; } = [];

    public Dictionary<short, decimal?> PreviousCloseValues { get; } = [];

    public Dictionary<short, List<decimal>> HourlyValues { get; } = [];

    public int LiveMarketplaceCount { get; set; } = 4;

    public List<DailyCloseValue> DailyWrites { get; } = [];

    public List<DateTime> MarketplaceQueries { get; } = [];

    public Task<IReadOnlyList<short>> ReadIndexIdentifiersToCloseAsync(CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyList<short>>([.. Indexes.Values
            .Where(index => index.Status is nameof(IndexStatus.Live) or nameof(IndexStatus.Draft))
            .Select(index => index.Identifier)
            .Order()]);

    public Task<CloseIndexRow?> ReadIndexAsync(short indexIdentifier, CancellationToken cancellationToken) =>
        Task.FromResult(Indexes.TryGetValue(indexIdentifier, out var index) ? index : null);

    public Task<IReadOnlyList<ConstituentCloseRow>> ReadCurrentConstituentsAsync(short indexIdentifier, DateOnly day, CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyList<ConstituentCloseRow>>([.. Current(indexIdentifier)
            .OrderBy(row => row.Position)
            .Select(row => new ConstituentCloseRow(
                row.VariantIdentifier,
                row.Units,
                row.Weight,
                row.Position,
                ClosePrices.TryGetValue(row.VariantIdentifier, out var close) ? close : null,
                LastHourly.TryGetValue(row.VariantIdentifier, out var hourly) ? hourly.BucketStartUtc : null,
                LastHourly.TryGetValue(row.VariantIdentifier, out var priced) && priced.HasPrice,
                false,
                false,
                null))]);

    public Task<StoredDailyClose?> ReadDailyCloseAsync(short indexIdentifier, DateOnly day, CancellationToken cancellationToken) =>
        Task.FromResult(DailyCloses.TryGetValue((indexIdentifier, day), out var stored) ? stored : null);

    public Task<decimal?> ReadPreviousFinalCloseAsync(short indexIdentifier, DateOnly day, CancellationToken cancellationToken) =>
        Task.FromResult(DailyCloses
            .Where(entry => entry.Key.Index == indexIdentifier && entry.Key.Day < day && entry.Value.IsFinal)
            .OrderByDescending(entry => entry.Key.Day)
            .Select(entry => (decimal?)entry.Value.Value)
            .FirstOrDefault());

    public Task<IReadOnlyList<decimal>> ReadHourlyValuesAsync(short indexIdentifier, DateOnly day, CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyList<decimal>>(HourlyValues.TryGetValue(indexIdentifier, out var values) ? values : []);

    public Task<int> CountLiveMarketplacesAsync(DateTime seenSinceUtc, CancellationToken cancellationToken)
    {
        MarketplaceQueries.Add(seenSinceUtc);
        return Task.FromResult(LiveMarketplaceCount);
    }

    public Task<bool> WriteDailyCloseAsync(DailyCloseValue close, CancellationToken cancellationToken)
    {
        var key = (close.IndexIdentifier, DateOnly.FromDateTime(close.PeriodStartUtc));
        if (DailyCloses.TryGetValue(key, out var stored) && stored.IsFinal)
        {
            return Task.FromResult(false);
        }

        DailyWrites.Add(close);
        DailyCloses[key] = new StoredDailyClose(close.Value, close.IsFinal);
        if (close.IsFinal)
        {
            PreviousCloseValues[close.IndexIdentifier] = close.Value;
        }

        return Task.FromResult(true);
    }

    public Task RemoveConstituentsAsync(
        short indexIdentifier,
        DateOnly day,
        IReadOnlyCollection<int> removedVariantIdentifiers,
        IReadOnlyList<ConstituentChange> remaining,
        decimal divisor,
        CancellationToken cancellationToken)
    {
        foreach (var row in Current(indexIdentifier).Where(row => removedVariantIdentifiers.Contains(row.VariantIdentifier)).ToList())
        {
            row.EffectiveToDate = day;
        }

        foreach (var change in remaining)
        {
            var row = Current(indexIdentifier).Single(candidate => candidate.VariantIdentifier == change.VariantIdentifier);
            row.Units = change.Units;
            row.Weight = change.Weight;
            row.Position = change.Position;
        }

        Indexes[indexIdentifier] = Indexes[indexIdentifier] with { Divisor = divisor };
        return Task.CompletedTask;
    }

    public Task<IReadOnlyDictionary<int, decimal>> ReadClosePricesAsync(IReadOnlyCollection<int> variantIdentifiers, DateOnly day, CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyDictionary<int, decimal>>(ClosePrices
            .Where(entry => variantIdentifiers.Contains(entry.Key))
            .ToDictionary(entry => entry.Key, entry => entry.Value));

    public Task<bool> HasConstituentsEndingOnAsync(short indexIdentifier, DateOnly day, CancellationToken cancellationToken) =>
        Task.FromResult(Constituents.Any(row => row.IndexIdentifier == indexIdentifier && row.EffectiveToDate == day));

    public Task<bool> HasConstituentsFromAsync(short indexIdentifier, DateOnly effectiveFromDate, CancellationToken cancellationToken) =>
        Task.FromResult(Constituents.Any(row => row.IndexIdentifier == indexIdentifier && row.EffectiveFromDate == effectiveFromDate));

    public Task<bool> ReplaceConstituentsAsync(
        short indexIdentifier,
        DateOnly day,
        IReadOnlyList<ConstituentChange> constituents,
        decimal divisor,
        bool makeLive,
        CancellationToken cancellationToken)
    {
        if (Constituents.Any(row => row.IndexIdentifier == indexIdentifier && row.EffectiveFromDate == day.AddDays(1)))
        {
            return Task.FromResult(false);
        }

        foreach (var row in Current(indexIdentifier).ToList())
        {
            row.EffectiveToDate = day;
        }

        foreach (var change in constituents)
        {
            Constituents.Add(new FakeConstituentRow
            {
                IndexIdentifier = indexIdentifier,
                EffectiveFromDate = day.AddDays(1),
                VariantIdentifier = change.VariantIdentifier,
                Units = change.Units,
                Weight = change.Weight,
                Position = change.Position,
            });
        }

        var index = Indexes[indexIdentifier];
        Indexes[indexIdentifier] = index with { Divisor = divisor, Status = makeLive ? nameof(IndexStatus.Live) : index.Status };
        return Task.FromResult(true);
    }

    /// <summary>Σ units × close price ÷ divisor of the current constituents, unrounded.</summary>
    public decimal CurrentValue(short indexIdentifier) =>
        Current(indexIdentifier).Sum(row => row.Units * ClosePrices[row.VariantIdentifier]) / Indexes[indexIdentifier].Divisor;

    public IEnumerable<FakeConstituentRow> Current(short indexIdentifier) =>
        Constituents.Where(row => row.IndexIdentifier == indexIdentifier && row.EffectiveToDate is null);
}

/// <summary>Records every call of <see cref="ICacheInvalidationEventWriter"/>.</summary>
internal sealed class RecordingCloseCacheWriter : ICacheInvalidationEventWriter
{
    public List<(IReadOnlyCollection<string> Tags, bool PurgesEdge)> Calls { get; } = [];

    public Task WriteAsync(IReadOnlyCollection<string> tags, bool purgesEdge, CancellationToken cancellationToken)
    {
        Calls.Add(([.. tags], purgesEdge));
        return Task.CompletedTask;
    }
}

/// <summary>An <see cref="IIndexSelectionRule"/> that returns fixed candidates and records its calls.</summary>
internal sealed class FakeSelectionRule(string selectionRuleName, IReadOnlyList<IndexCandidate> candidates) : IIndexSelectionRule
{
    public string SelectionRuleName { get; } = selectionRuleName;

    public List<(short IndexIdentifier, DateOnly AsOfDate)> Calls { get; } = [];

    public Task<IReadOnlyList<IndexCandidate>> SelectAsync(IndexDefinitionOptions definition, short indexIdentifier, DateOnly asOfDate, CancellationToken cancellationToken)
    {
        Calls.Add((indexIdentifier, asOfDate));
        return Task.FromResult(candidates);
    }
}

/// <summary>An <see cref="IIndexDirectValueProvider"/> that returns a fixed value and records its calls.</summary>
internal sealed class FakeCloseValueProvider(string selectionRuleName, decimal? value) : IIndexDirectValueProvider
{
    public string SelectionRuleName { get; } = selectionRuleName;

    public List<(short IndexIdentifier, DateTime AsOfUtc)> Calls { get; } = [];

    public Task<decimal?> GetValueAsync(short indexIdentifier, DateTime asOfUtc, CancellationToken cancellationToken)
    {
        Calls.Add((indexIdentifier, asOfUtc));
        return Task.FromResult(value);
    }
}

/// <summary>Records the days the <see cref="DailyRollupRecomputer"/> recomputes (both of its writers are faked).</summary>
internal sealed class RecordingDailyWriters : IDailyRollupWriter, IReferencePriceDailyWriter
{
    public List<DateOnly> RolledUpDays { get; } = [];

    public Task<int> RollUpAsync(DateOnly fromDate, DateOnly toDateInclusive, CancellationToken cancellationToken)
    {
        RolledUpDays.Add(fromDate);
        return Task.FromResult(0);
    }

    public Task<int> UpsertAsync(DateOnly priceDate, bool isToday, CancellationToken cancellationToken) => Task.FromResult(0);
}

/// <summary>Builds an <see cref="IndexDailyCloseCalculator"/> over the fakes with the documented defaults.</summary>
internal sealed class CloseHarness
{
    public static readonly DateOnly Day = new(2026, 12, 31);

    private readonly Dictionary<string, string?> settings = [];

    public FakeIndexDailyCloseStore Store { get; } = new();

    public RecordingCloseCacheWriter CacheWriter { get; } = new();

    public RecordingDailyWriters DailyWriters { get; } = new();

    public List<IIndexSelectionRule> SelectionRules { get; } = [];

    public List<IIndexDirectValueProvider> Providers { get; } = [];

    public IndexDailyCloseJobOptions Gate { get; } = new();

    public void Set(string key, string? value) => settings[key] = value;

    public void AddIndex(short identifier, string slug, decimal divisor, string status = "Live", decimal baseValue = 1000m, DateOnly? baseDate = null) =>
        Store.Indexes[identifier] = new CloseIndexRow(identifier, slug, slug, status, divisor, baseValue, baseDate ?? new DateOnly(2026, 12, 1));

    public void AddConstituent(short index, int variant, decimal units, decimal weight, decimal closePrice, bool hasPrice = true, DateTime? lostAtUtc = null)
    {
        Store.Constituents.Add(new FakeConstituentRow
        {
            IndexIdentifier = index,
            EffectiveFromDate = new DateOnly(2026, 12, 1),
            VariantIdentifier = variant,
            Units = units,
            Weight = weight,
            Position = (short)(Store.Constituents.Count(row => row.IndexIdentifier == index) + 1),
        });
        Store.ClosePrices[variant] = closePrice;
        Store.LastHourly[variant] = hasPrice
            ? (new DateTime(2026, 12, 31, 20, 0, 0, DateTimeKind.Utc), true)
            : (lostAtUtc ?? new DateTime(2026, 12, 30, 10, 0, 0, DateTimeKind.Utc), false);
    }

    public IndexDailyCloseCalculator Create()
    {
        var configuration = new ConfigurationBuilder().AddInMemoryCollection(settings).Build();
        var recomputer = new DailyRollupRecomputer(
            DailyWriters,
            DailyWriters,
            new FakeTimeProvider(new DateTimeOffset(2027, 1, 1, 0, 10, 0, TimeSpan.Zero)),
            NullLogger<DailyRollupRecomputer>.Instance);
        return new IndexDailyCloseCalculator(
            Store,
            recomputer,
            SelectionRules,
            Providers,
            CacheWriter,
            configuration,
            Options.Create(new IndexCalculationJobOptions()),
            Options.Create(Gate),
            Options.Create(new IndexDailyCloseFreshnessOptions()),
            NullLogger<IndexDailyCloseCalculator>.Instance);
    }
}
