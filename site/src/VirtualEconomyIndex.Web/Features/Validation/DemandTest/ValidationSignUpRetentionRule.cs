using MySqlConnector;
using VirtualEconomyIndex.Worker.Jobs.DataRetentionJob;

namespace VirtualEconomyIndex.Web.Features.Validation.DemandTest;

/// <summary>
/// Deletes sign-ups past <c>delete_after_utc</c> in batches (task VAL-005). <c>DataRetentionJob</c> runs it daily inside the
/// scheduled <c>/jobs/run</c> calls (TECH-4).
/// </summary>
public sealed class ValidationSignUpRetentionRule(MySqlDataSource dataSource) : IRetentionRule
{
    public const string Statement =
        "DELETE FROM validation_sign_ups WHERE delete_after_utc < @nowUtc ORDER BY delete_after_utc LIMIT @batchSize";

    public string TableName => "validation_sign_ups";

    public async Task<int> DeleteBatchAsync(DateTime nowUtc, int batchSize, CancellationToken cancellationToken)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(batchSize);

        await using var connection = await dataSource.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        await using var command = connection.CreateCommand();
        command.CommandText = Statement;
        command.Parameters.AddWithValue("@nowUtc", nowUtc);
        command.Parameters.AddWithValue("@batchSize", batchSize);
        return await command.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
    }
}
