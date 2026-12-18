using Microsoft.Extensions.Options;
using MySqlConnector;

namespace VirtualEconomyIndex.Worker.Jobs.DataRetentionJob.Rules;

/// <summary>Deletes rows of <c>market_capitalisation_snapshots</c> past <c>Retention:HourlyRollupDays</c>.</summary>
public sealed class IntradayMarketCapitalisationSnapshotRetentionRule(MySqlDataSource dataSource, IOptions<DataRetentionJobOptions> options) : SqlRetentionRule(dataSource)
{
    public override string TableName => "market_capitalisation_snapshots";

    protected override string Statement =>
        "DELETE FROM market_capitalisation_snapshots WHERE is_daily_close = 0 AND snapshot_at_utc < @cutoff LIMIT @batchSize";

    protected override void AddParameters(MySqlParameterCollection parameters, DateTime nowUtc)
    {
        AddCutoff(parameters, nowUtc, options.Value.HourlyRollupDays);
    }
}
