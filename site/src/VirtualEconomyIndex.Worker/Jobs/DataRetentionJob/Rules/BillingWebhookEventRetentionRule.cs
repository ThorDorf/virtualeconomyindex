using Microsoft.Extensions.Options;
using MySqlConnector;

namespace VirtualEconomyIndex.Worker.Jobs.DataRetentionJob.Rules;

/// <summary>Deletes rows of <c>billing_webhook_events</c> past <c>Retention:WebhookEventDays</c>.</summary>
public sealed class BillingWebhookEventRetentionRule(MySqlDataSource dataSource, IOptions<DataRetentionJobOptions> options) : SqlRetentionRule(dataSource)
{
    public override string TableName => "billing_webhook_events";

    protected override string Statement =>
        "DELETE FROM billing_webhook_events WHERE processed_at_utc IS NOT NULL AND created_at_utc < @cutoff LIMIT @batchSize";

    protected override void AddParameters(MySqlParameterCollection parameters, DateTime nowUtc)
    {
        AddCutoff(parameters, nowUtc, options.Value.WebhookEventDays);
    }
}
