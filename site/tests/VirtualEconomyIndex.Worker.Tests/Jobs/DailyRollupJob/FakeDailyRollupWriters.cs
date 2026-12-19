using VirtualEconomyIndex.Data.Writers;
using VirtualEconomyIndex.Worker.Jobs.DailyRollupJob;

namespace VirtualEconomyIndex.Worker.Tests.Jobs.DailyRollupJob;

/// <summary>Records the calls of the recomputer; every call reports a fixed number of rows and appends to a shared call log.</summary>
internal sealed class FakeDailyRollupWriter(List<string> callLog) : IDailyRollupWriter
{
    public int RowsPerRollUp { get; init; } = 2;

    public List<(DateOnly FromDate, DateOnly ToDateInclusive)> RollUps { get; } = [];

    public Task<int> RollUpAsync(DateOnly fromDate, DateOnly toDateInclusive, CancellationToken cancellationToken)
    {
        RollUps.Add((fromDate, toDateInclusive));
        callLog.Add($"rollup {fromDate:yyyy-MM-dd}");
        return Task.FromResult(RowsPerRollUp);
    }
}

/// <summary>Records the calls of the recomputer to <see cref="IReferencePriceDailyWriter"/>.</summary>
internal sealed class FakeReferencePriceDailyWriter(List<string> callLog) : IReferencePriceDailyWriter
{
    public int RowsPerUpsert { get; init; } = 3;

    public List<(DateOnly Date, bool IsToday)> Upserts { get; } = [];

    public Task<int> UpsertAsync(DateOnly priceDate, bool isToday, CancellationToken cancellationToken)
    {
        Upserts.Add((priceDate, isToday));
        callLog.Add($"reference {priceDate:yyyy-MM-dd}");
        return Task.FromResult(RowsPerUpsert);
    }
}
