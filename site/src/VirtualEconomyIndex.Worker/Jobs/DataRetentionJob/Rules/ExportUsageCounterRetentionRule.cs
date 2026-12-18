using Microsoft.Extensions.Options;
using MySqlConnector;

namespace VirtualEconomyIndex.Worker.Jobs.DataRetentionJob.Rules;

/// <summary>Deletes rows of <c>export_usage_counters</c> past <c>Retention:ExportUsageCounterDays</c>.</summary>
public sealed class ExportUsageCounterRetentionRule(MySqlDataSource dataSource, IOptions<DataRetentionJobOptions> options) : SqlRetentionRule(dataSource)
{
    public override string TableName => "export_usage_counters";

    protected override string Statement =>
        "DELETE FROM export_usage_counters WHERE usage_date < @cutoff LIMIT @batchSize";

    protected override void AddParameters(MySqlParameterCollection parameters, DateTime nowUtc)
    {
        AddCutoff(parameters, nowUtc, options.Value.ExportUsageCounterDays);
    }
}
