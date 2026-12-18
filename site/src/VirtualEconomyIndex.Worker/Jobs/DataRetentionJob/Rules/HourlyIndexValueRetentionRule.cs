using Microsoft.Extensions.Options;
using MySqlConnector;

namespace VirtualEconomyIndex.Worker.Jobs.DataRetentionJob.Rules;

/// <summary>Deletes rows of <c>index_values</c> past <c>Retention:HourlyRollupDays</c>.</summary>
public sealed class HourlyIndexValueRetentionRule(MySqlDataSource dataSource, IOptions<DataRetentionJobOptions> options) : SqlRetentionRule(dataSource)
{
    public override string TableName => "index_values";

    protected override string Statement =>
        "DELETE FROM index_values WHERE granularity = 'Hourly' AND period_start_utc < @cutoff LIMIT @batchSize";

    protected override void AddParameters(MySqlParameterCollection parameters, DateTime nowUtc)
    {
        AddCutoff(parameters, nowUtc, options.Value.HourlyRollupDays);
    }
}
