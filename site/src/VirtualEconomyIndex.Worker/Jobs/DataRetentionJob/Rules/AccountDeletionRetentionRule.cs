using Microsoft.Extensions.Options;
using MySqlConnector;

namespace VirtualEconomyIndex.Worker.Jobs.DataRetentionJob.Rules;

/// <summary>Deletes rows of <c>account_deletions</c> past <c>Retention:AccountDeletionLogDays</c>.</summary>
public sealed class AccountDeletionRetentionRule(MySqlDataSource dataSource, IOptions<DataRetentionJobOptions> options) : SqlRetentionRule(dataSource)
{
    public override string TableName => "account_deletions";

    protected override string Statement =>
        "DELETE FROM account_deletions WHERE deleted_at_utc < @cutoff LIMIT @batchSize";

    protected override void AddParameters(MySqlParameterCollection parameters, DateTime nowUtc)
    {
        AddCutoff(parameters, nowUtc, options.Value.AccountDeletionLogDays);
    }
}
