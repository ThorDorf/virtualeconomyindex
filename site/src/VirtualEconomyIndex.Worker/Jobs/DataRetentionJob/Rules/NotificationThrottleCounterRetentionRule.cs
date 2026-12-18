using Microsoft.Extensions.Options;
using MySqlConnector;

namespace VirtualEconomyIndex.Worker.Jobs.DataRetentionJob.Rules;

/// <summary>Deletes rows of <c>notification_throttle_counters</c> past <c>Retention:ThrottleCounterDays</c>.</summary>
public sealed class NotificationThrottleCounterRetentionRule(MySqlDataSource dataSource, IOptions<DataRetentionJobOptions> options) : SqlRetentionRule(dataSource)
{
    public override string TableName => "notification_throttle_counters";

    protected override string Statement =>
        "DELETE FROM notification_throttle_counters WHERE usage_date < @cutoff LIMIT @batchSize";

    protected override void AddParameters(MySqlParameterCollection parameters, DateTime nowUtc)
    {
        AddCutoff(parameters, nowUtc, options.Value.ThrottleCounterDays);
    }
}
