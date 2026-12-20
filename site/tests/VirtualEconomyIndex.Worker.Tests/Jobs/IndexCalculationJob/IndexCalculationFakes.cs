using VirtualEconomyIndex.Worker.CacheInvalidation;
using VirtualEconomyIndex.Worker.Jobs.IndexCalculationJob;
using VirtualEconomyIndex.Worker.Jobs.IndexCalculationJob.Contracts;

namespace VirtualEconomyIndex.Worker.Tests.Jobs.IndexCalculationJob;

/// <summary>An <see cref="IIndexCalculationStore"/> in memory that records every write.</summary>
internal sealed class FakeIndexCalculationStore : IIndexCalculationStore
{
    public List<LiveIndexRow> Indexes { get; } = [];

    public Dictionary<short, List<ConstituentPriceRow>> Constituents { get; } = [];

    public List<HourlyIndexValue> Writes { get; } = [];

    public List<DateOnly> AsOfDates { get; } = [];

    /// <summary>What <see cref="WriteHourlyValueAsync"/> answers: did the stored figures change.</summary>
    public bool WriteChangesRows { get; set; } = true;

    public Task<IReadOnlyList<LiveIndexRow>> ReadLiveIndexesAsync(CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyList<LiveIndexRow>>(Indexes);

    public Task<IReadOnlyList<ConstituentPriceRow>> ReadConstituentPricesAsync(short indexIdentifier, DateOnly asOfDate, CancellationToken cancellationToken)
    {
        AsOfDates.Add(asOfDate);
        return Task.FromResult<IReadOnlyList<ConstituentPriceRow>>(Constituents.TryGetValue(indexIdentifier, out var rows) ? rows : []);
    }

    public Task<bool> WriteHourlyValueAsync(HourlyIndexValue value, CancellationToken cancellationToken)
    {
        Writes.Add(value);
        return Task.FromResult(WriteChangesRows);
    }
}

/// <summary>Records every call of <see cref="ICacheInvalidationEventWriter"/>.</summary>
internal sealed class RecordingIndexCacheWriter : ICacheInvalidationEventWriter
{
    public List<(IReadOnlyCollection<string> Tags, bool PurgesEdge)> Calls { get; } = [];

    public Task WriteAsync(IReadOnlyCollection<string> tags, bool purgesEdge, CancellationToken cancellationToken)
    {
        Calls.Add(([.. tags], purgesEdge));
        return Task.CompletedTask;
    }
}

/// <summary>An <see cref="IIndexDirectValueProvider"/> that returns a fixed value and records its calls.</summary>
internal sealed class FakeDirectValueProvider(string selectionRuleName, decimal? value) : IIndexDirectValueProvider
{
    public string SelectionRuleName { get; } = selectionRuleName;

    public List<(short IndexIdentifier, DateTime AsOfUtc)> Calls { get; } = [];

    public Task<decimal?> GetValueAsync(short indexIdentifier, DateTime asOfUtc, CancellationToken cancellationToken)
    {
        Calls.Add((indexIdentifier, asOfUtc));
        return Task.FromResult(value);
    }
}

/// <summary>An <see cref="IIndexCalculationRunner"/> that returns a fixed summary and records its calls.</summary>
internal sealed class FakeIndexCalculationRunner(IndexCalculationSummary summary) : IIndexCalculationRunner
{
    public List<DateTime> Calls { get; } = [];

    public Task<IndexCalculationSummary> CalculateAsync(DateTime asOfUtc, CancellationToken cancellationToken)
    {
        Calls.Add(asOfUtc);
        return Task.FromResult(summary);
    }
}
