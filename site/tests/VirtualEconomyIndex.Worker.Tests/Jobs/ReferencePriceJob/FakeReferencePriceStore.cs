using VirtualEconomyIndex.Worker.CacheInvalidation;
using VirtualEconomyIndex.Worker.Jobs.ReferencePriceJob;

namespace VirtualEconomyIndex.Worker.Tests.Jobs.ReferencePriceJob;

/// <summary>An in-memory <see cref="IReferencePriceStore"/>: variants with the time their summaries last changed or were seen.</summary>
internal sealed class FakeReferencePriceStore(List<string> callLog) : IReferencePriceStore
{
    public SortedDictionary<int, DateTime> Variants { get; } = [];

    public List<ReferencePriceAskRow> Asks { get; } = [];

    public Dictionary<int, decimal> PreviousCloses { get; } = [];

    public List<ReferencePriceChangedItem> ChangedItems { get; } = [];

    public List<IReadOnlyList<ReferencePriceRow>> Upserts { get; } = [];

    public List<DateTime?> ChangedSinceArguments { get; } = [];

    public List<DateTime> OldestSeenArguments { get; } = [];

    public Exception? UpsertFailure { get; set; }

    public Task<IReadOnlyList<int>> ReadVariantBatchAsync(
        int afterVariantIdentifier,
        DateTime? changedSinceUtc,
        int batchSize,
        CancellationToken cancellationToken)
    {
        ChangedSinceArguments.Add(changedSinceUtc);
        IReadOnlyList<int> batch = Variants
            .Where(pair => pair.Key > afterVariantIdentifier && (changedSinceUtc is null || pair.Value >= changedSinceUtc))
            .Select(pair => pair.Key)
            .Take(batchSize)
            .ToList();
        return Task.FromResult(batch);
    }

    public Task<IReadOnlyList<ReferencePriceAskRow>> ReadEligibleAsksAsync(
        int firstVariantIdentifier,
        int lastVariantIdentifier,
        DateTime oldestSeenAtUtc,
        CancellationToken cancellationToken)
    {
        OldestSeenArguments.Add(oldestSeenAtUtc);
        IReadOnlyList<ReferencePriceAskRow> rows = Asks
            .Where(ask => ask.VariantIdentifier >= firstVariantIdentifier && ask.VariantIdentifier <= lastVariantIdentifier)
            .Where(ask => ask.LastSeenAtUtc >= oldestSeenAtUtc)
            .ToList();
        return Task.FromResult(rows);
    }

    public Task<IReadOnlyDictionary<int, decimal>> ReadPreviousDailyClosesAsync(
        int firstVariantIdentifier,
        int lastVariantIdentifier,
        DateOnly beforeDate,
        CancellationToken cancellationToken)
    {
        IReadOnlyDictionary<int, decimal> closes = PreviousCloses
            .Where(pair => pair.Key >= firstVariantIdentifier && pair.Key <= lastVariantIdentifier)
            .ToDictionary(pair => pair.Key, pair => pair.Value);
        return Task.FromResult(closes);
    }

    public Task UpsertAsync(IReadOnlyList<ReferencePriceRow> rows, CancellationToken cancellationToken)
    {
        if (UpsertFailure is not null)
        {
            throw UpsertFailure;
        }

        Upserts.Add(rows);
        callLog.Add("upsert " + string.Join(',', rows.Select(row => row.VariantIdentifier)));
        return Task.CompletedTask;
    }

    public Task<int> CountChangedVariantsAsync(DateTime changedAtUtc, CancellationToken cancellationToken) =>
        Task.FromResult(ChangedItems.Count);

    public Task<IReadOnlyList<ReferencePriceChangedItem>> ReadChangedItemsAsync(DateTime changedAtUtc, int limit, CancellationToken cancellationToken)
    {
        IReadOnlyList<ReferencePriceChangedItem> items = ChangedItems.Take(limit).ToList();
        return Task.FromResult(items);
    }

    public Task<IReadOnlyList<short>> ReadChangedGamesAsync(DateTime changedAtUtc, CancellationToken cancellationToken)
    {
        IReadOnlyList<short> games = ChangedItems.Select(item => item.GameIdentifier).Distinct().Order().ToList();
        return Task.FromResult(games);
    }
}

/// <summary>Records every call of <see cref="ICacheInvalidationEventWriter"/>.</summary>
internal sealed class RecordingCacheInvalidationEventWriter : ICacheInvalidationEventWriter
{
    public List<(IReadOnlyCollection<string> Tags, bool PurgesEdge)> Calls { get; } = [];

    public Task WriteAsync(IReadOnlyCollection<string> tags, bool purgesEdge, CancellationToken cancellationToken)
    {
        Calls.Add((tags, purgesEdge));
        return Task.CompletedTask;
    }
}

/// <summary>An <see cref="IReferencePriceStep"/> that appends its calls to a shared log.</summary>
internal sealed class RecordingReferencePriceStep(int order, List<string> callLog) : IReferencePriceStep
{
    public int Order { get; } = order;

    public Task ExecuteAsync(IReadOnlyCollection<int> recomputedVariantIdentifiers, bool isFullRun, CancellationToken cancellationToken)
    {
        callLog.Add($"step {Order} {string.Join(',', recomputedVariantIdentifiers)} full={isFullRun}");
        return Task.CompletedTask;
    }
}
