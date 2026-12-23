using VirtualEconomyIndex.Data.Writers;

namespace VirtualEconomyIndex.Worker.Tests.Jobs.HourlyRollupJob;

/// <summary>Records the calls of the job and the recomputer; every rollup call reports <see cref="RowsPerRollUp"/> rows.</summary>
internal sealed class FakeHourlyRollupWriter : IHourlyRollupWriter
{
    public int RowsPerRollUp { get; init; } = 2;

    public int RowsPerSnapshot { get; init; } = 3;

    public List<(DateTime FromHourUtc, DateTime ToHourExclusiveUtc)> RollUps { get; } = [];

    public List<(DateTime FromHourUtc, DateTime ToHourExclusiveUtc)> Snapshots { get; } = [];

    public Task<int> RollUpAsync(DateTime fromHourUtc, DateTime toHourExclusiveUtc, CancellationToken cancellationToken)
    {
        RollUps.Add((fromHourUtc, toHourExclusiveUtc));
        return Task.FromResult(RowsPerRollUp);
    }

    public Task<int> SnapshotReferencePricesAsync(DateTime fromHourUtc, DateTime toHourExclusiveUtc, CancellationToken cancellationToken)
    {
        Snapshots.Add((fromHourUtc, toHourExclusiveUtc));
        return Task.FromResult(RowsPerSnapshot);
    }
}
