using VirtualEconomyIndex.Worker.Jobs.ReferencePriceJobChanges;

namespace VirtualEconomyIndex.Worker.Tests.Jobs.ReferencePriceJobChanges;

/// <summary>An in-memory <see cref="IReferencePriceChangeStore"/> that counts every call.</summary>
internal sealed class FakeReferencePriceChangeStore : IReferencePriceChangeStore
{
    public Dictionary<int, ReferencePriceCurrentRow> Current { get; } = [];

    public Dictionary<int, decimal> Hourly { get; } = [];

    public Dictionary<(int Variant, int DaysAgo), decimal> DailyByDaysAgo { get; } = [];

    public Dictionary<int, decimal> Volumes { get; } = [];

    public DateTime? LastFullRefresh { get; set; }

    public List<ReferencePriceChangeRow> Updated { get; } = [];

    public List<DateTime> HourlyCutoffs { get; } = [];

    public List<DateOnly> DailyDates { get; } = [];

    public int StatementCount { get; private set; }

    public int WriteRefreshCount { get; private set; }

    public Task<IReadOnlyList<ReferencePriceCurrentRow>> ReadCurrentRowsAsync(IReadOnlyList<int> variantIdentifiers, CancellationToken cancellationToken)
    {
        StatementCount++;
        return Task.FromResult<IReadOnlyList<ReferencePriceCurrentRow>>(
            [.. variantIdentifiers.Where(Current.ContainsKey).Select(variant => Current[variant])]);
    }

    public Task<IReadOnlyList<ReferencePriceHistoryRow>> ReadHourlyPricesAsync(
        IReadOnlyList<int> variantIdentifiers,
        DateTime atOrBeforeUtc,
        CancellationToken cancellationToken)
    {
        StatementCount++;
        HourlyCutoffs.Add(atOrBeforeUtc);
        return Task.FromResult<IReadOnlyList<ReferencePriceHistoryRow>>(
            [.. variantIdentifiers.Where(Hourly.ContainsKey).Select(variant => new ReferencePriceHistoryRow(variant, Hourly[variant]))]);
    }

    public Task<IReadOnlyList<ReferencePriceHistoryRow>> ReadDailyClosesAsync(
        IReadOnlyList<int> variantIdentifiers,
        DateOnly priceDate,
        CancellationToken cancellationToken)
    {
        StatementCount++;
        DailyDates.Add(priceDate);
        var daysAgo = DailyReferenceToday.DayNumber - priceDate.DayNumber;
        return Task.FromResult<IReadOnlyList<ReferencePriceHistoryRow>>(
            [.. variantIdentifiers
                .Where(variant => DailyByDaysAgo.ContainsKey((variant, daysAgo)))
                .Select(variant => new ReferencePriceHistoryRow(variant, DailyByDaysAgo[(variant, daysAgo)]))]);
    }

    public Dictionary<int, decimal[]> TradingCardCloses { get; } = [];

    public Task<IReadOnlyList<ReferencePriceHistoryRow>> ReadTradingCardClosesAsync(
        IReadOnlyList<int> variantIdentifiers,
        DateOnly afterDate,
        CancellationToken cancellationToken)
    {
        StatementCount++;
        return Task.FromResult<IReadOnlyList<ReferencePriceHistoryRow>>(
            [.. variantIdentifiers
                .Where(TradingCardCloses.ContainsKey)
                .SelectMany(variant => TradingCardCloses[variant].Select(close => new ReferencePriceHistoryRow(variant, close)))]);
    }

    public DateOnly DailyReferenceToday { get; set; }

    public Task<IReadOnlyList<ReferencePriceVolumeRow>> ReadVolumesAsync(
        IReadOnlyList<int> variantIdentifiers,
        DateTime oldestSeenAtUtc,
        CancellationToken cancellationToken)
    {
        StatementCount++;
        return Task.FromResult<IReadOnlyList<ReferencePriceVolumeRow>>(
            [.. variantIdentifiers.Where(Volumes.ContainsKey).Select(variant => new ReferencePriceVolumeRow(variant, Volumes[variant]))]);
    }

    public Dictionary<int, bool> TradedEnough { get; } = [];

    public Task<IReadOnlyDictionary<int, bool>> ReadTradedEnoughAsync(
        IReadOnlyList<int> variantIdentifiers,
        string gameSlug,
        ReferencePriceChangeRuleOptions rule,
        DateOnly tradedSince,
        CancellationToken cancellationToken)
    {
        StatementCount++;
        return Task.FromResult<IReadOnlyDictionary<int, bool>>(TradedEnough.Where(entry => variantIdentifiers.Contains(entry.Key)).ToDictionary());
    }

    public Task UpdateAsync(IReadOnlyList<ReferencePriceChangeRow> rows, CancellationToken cancellationToken)
    {
        StatementCount++;
        Updated.AddRange(rows);
        return Task.CompletedTask;
    }

    public Task<IReadOnlyList<int>> ReadPricedVariantsAsync(int afterVariantIdentifier, int batchSize, CancellationToken cancellationToken)
    {
        StatementCount++;
        return Task.FromResult<IReadOnlyList<int>>(
            [.. Current.Values
                .Where(row => row.Price is not null && row.VariantIdentifier > afterVariantIdentifier)
                .Select(row => row.VariantIdentifier)
                .Order()
                .Take(batchSize)]);
    }

    public Task<DateTime?> ReadLastFullRefreshAsync(CancellationToken cancellationToken)
    {
        StatementCount++;
        return Task.FromResult(LastFullRefresh);
    }

    public Task WriteLastFullRefreshAsync(DateTime refreshedAtUtc, CancellationToken cancellationToken)
    {
        StatementCount++;
        WriteRefreshCount++;
        LastFullRefresh = refreshedAtUtc;
        return Task.CompletedTask;
    }
}
