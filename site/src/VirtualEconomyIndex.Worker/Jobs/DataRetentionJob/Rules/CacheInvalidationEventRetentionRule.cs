using Microsoft.Extensions.Options;
using MySqlConnector;

namespace VirtualEconomyIndex.Worker.Jobs.DataRetentionJob.Rules;

/// <summary>Deletes rows of <c>cache_invalidation_events</c> past <c>Retention:CacheInvalidationEventDays</c>.</summary>
public sealed class CacheInvalidationEventRetentionRule(MySqlDataSource dataSource, IOptions<DataRetentionJobOptions> options) : SqlRetentionRule(dataSource)
{
    public override string TableName => "cache_invalidation_events";

    protected override string Statement =>
        "DELETE FROM cache_invalidation_events WHERE created_at_utc < @cutoff LIMIT @batchSize";

    protected override void AddParameters(MySqlParameterCollection parameters, DateTime nowUtc)
    {
        AddCutoff(parameters, nowUtc, options.Value.CacheInvalidationEventDays);
    }
}
