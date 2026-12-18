using Microsoft.Extensions.Options;
using MySqlConnector;

namespace VirtualEconomyIndex.Worker.Jobs.DataRetentionJob.Rules;

/// <summary>Deletes rows of <c>affiliate_clicks</c> past <c>Retention:AffiliateClickDays</c>.</summary>
public sealed class AffiliateClickRetentionRule(MySqlDataSource dataSource, IOptions<DataRetentionJobOptions> options) : SqlRetentionRule(dataSource)
{
    public override string TableName => "affiliate_clicks";

    protected override string Statement =>
        "DELETE FROM affiliate_clicks WHERE clicked_at_utc < @cutoff LIMIT @batchSize";

    protected override void AddParameters(MySqlParameterCollection parameters, DateTime nowUtc)
    {
        AddCutoff(parameters, nowUtc, options.Value.AffiliateClickDays);
    }
}
