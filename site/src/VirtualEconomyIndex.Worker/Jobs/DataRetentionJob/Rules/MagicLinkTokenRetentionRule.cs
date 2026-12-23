using MySqlConnector;

namespace VirtualEconomyIndex.Worker.Jobs.DataRetentionJob.Rules;

/// <summary>Deletes sign-in links of <c>magic_link_tokens</c> a day after they expired. Used or not, they hold an email address and serve nothing.</summary>
public sealed class MagicLinkTokenRetentionRule(MySqlDataSource dataSource) : SqlRetentionRule(dataSource)
{
    private const int DaysAfterExpiry = 1;

    public override string TableName => "magic_link_tokens";

    protected override string Statement =>
        "DELETE FROM magic_link_tokens WHERE expires_at_utc < @cutoff LIMIT @batchSize";

    protected override void AddParameters(MySqlParameterCollection parameters, DateTime nowUtc)
    {
        AddCutoff(parameters, nowUtc, DaysAfterExpiry);
    }
}
