using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Data.Writers;

namespace VirtualEconomyIndex.Worker.Jobs.DataRetentionJob.Rules;

/// <summary>Deletes rows of <c>reference_price_hourly</c> past <c>Retention:HourlyRollupDays</c> through <see cref="IRetentionDeleter"/>; it writes no SQL.</summary>
public sealed class HourlyReferencePriceRetentionRule(IRetentionDeleter retentionDeleter, IOptions<DataRetentionJobOptions> options) : IRetentionRule
{
    public string TableName => "reference_price_hourly";

    public Task<int> DeleteBatchAsync(DateTime nowUtc, int batchSize, CancellationToken cancellationToken)
    {
        return retentionDeleter.DeleteBatchAsync(RetentionTable.ReferencePriceHourly, nowUtc.AddDays(-options.Value.HourlyRollupDays), batchSize, cancellationToken);
    }
}
