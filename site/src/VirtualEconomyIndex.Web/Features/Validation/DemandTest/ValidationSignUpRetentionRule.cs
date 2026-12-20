using MySqlConnector;
using VirtualEconomyIndex.Worker.Jobs.DataRetentionJob.Rules;

namespace VirtualEconomyIndex.Web.Features.Validation.DemandTest;

/// <summary>
/// Deletes rows of <c>validation_sign_ups</c> whose <c>delete_after_utc</c> has passed, one batch per call. Registered as an
/// <c>IRetentionRule</c> by <see cref="DemandTestModule"/>; <c>DataRetentionJob</c> runs it inside the scheduled job calls.
/// </summary>
public sealed class ValidationSignUpRetentionRule(MySqlDataSource dataSource) : SqlRetentionRule(dataSource)
{
    public override string TableName => "validation_sign_ups";

    protected override string Statement => "DELETE FROM validation_sign_ups WHERE delete_after_utc < @nowUtc LIMIT @batchSize";

    protected override void AddParameters(MySqlParameterCollection parameters, DateTime nowUtc)
    {
        parameters.AddWithValue("@nowUtc", nowUtc);
    }
}
