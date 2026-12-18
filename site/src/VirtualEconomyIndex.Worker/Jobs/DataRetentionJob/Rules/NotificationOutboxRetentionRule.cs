using Microsoft.Extensions.Options;
using MySqlConnector;

namespace VirtualEconomyIndex.Worker.Jobs.DataRetentionJob.Rules;

/// <summary>Deletes rows of <c>notification_outbox</c> past <c>Retention:NotificationOutboxDays</c>.</summary>
public sealed class NotificationOutboxRetentionRule(MySqlDataSource dataSource, IOptions<DataRetentionJobOptions> options) : SqlRetentionRule(dataSource)
{
    public override string TableName => "notification_outbox";

    protected override string Statement =>
        "DELETE FROM notification_outbox WHERE status IN ('Sent', 'Failed', 'Cancelled') AND created_at_utc < @cutoff LIMIT @batchSize";

    protected override void AddParameters(MySqlParameterCollection parameters, DateTime nowUtc)
    {
        AddCutoff(parameters, nowUtc, options.Value.NotificationOutboxDays);
    }
}
