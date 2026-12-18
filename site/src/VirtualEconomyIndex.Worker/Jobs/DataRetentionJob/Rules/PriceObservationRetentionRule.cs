using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Data.Writers;

namespace VirtualEconomyIndex.Worker.Jobs.DataRetentionJob.Rules;

/// <summary>Deletes rows of <c>price_observations</c> past <c>Retention:RawObservationDays</c> through <see cref="IRetentionDeleter"/>; it writes no SQL.</summary>
public sealed class PriceObservationRetentionRule(IRetentionDeleter retentionDeleter, IOptions<DataRetentionJobOptions> options) : IRetentionRule
{
    public string TableName => "price_observations";

    public Task<int> DeleteBatchAsync(DateTime nowUtc, int batchSize, CancellationToken cancellationToken)
    {
        return retentionDeleter.DeleteBatchAsync(RetentionTable.PriceObservations, nowUtc.AddDays(-options.Value.RawObservationDays), batchSize, cancellationToken);
    }
}
