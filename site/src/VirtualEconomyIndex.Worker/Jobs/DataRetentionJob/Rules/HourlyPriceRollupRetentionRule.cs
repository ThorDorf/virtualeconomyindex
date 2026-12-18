using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Data.Writers;

namespace VirtualEconomyIndex.Worker.Jobs.DataRetentionJob.Rules;

/// <summary>Deletes rows of <c>price_rollups_hourly</c> past <c>Retention:HourlyRollupDays</c> through <see cref="IRetentionDeleter"/>; it writes no SQL.</summary>
public sealed class HourlyPriceRollupRetentionRule(IRetentionDeleter retentionDeleter, IOptions<DataRetentionJobOptions> options) : IRetentionRule
{
    public string TableName => "price_rollups_hourly";

    public Task<int> DeleteBatchAsync(DateTime nowUtc, int batchSize, CancellationToken cancellationToken)
    {
        return retentionDeleter.DeleteBatchAsync(RetentionTable.PriceRollupsHourly, nowUtc.AddDays(-options.Value.HourlyRollupDays), batchSize, cancellationToken);
    }
}
