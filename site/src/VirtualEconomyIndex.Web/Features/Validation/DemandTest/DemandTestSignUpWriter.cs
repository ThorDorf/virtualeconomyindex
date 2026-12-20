using MySqlConnector;

namespace VirtualEconomyIndex.Web.Features.Validation.DemandTest;

/// <summary>One parameterised <c>INSERT</c>; the unique key <c>(experiment_key, normalized_email)</c> turns a repeat into "not inserted".</summary>
public sealed class DemandTestSignUpWriter(MySqlDataSource dataSource) : IDemandTestSignUpWriter
{
    public const string Statement =
        "INSERT INTO validation_sign_ups (experiment_key, arm_key, normalized_email, choice_keys, page_type, created_at_utc, delete_after_utc) " +
        "VALUES (@experimentKey, @armKey, @normalizedEmail, @choiceKeys, @pageType, @createdAtUtc, @deleteAfterUtc)";

    public async Task<bool> TryInsertAsync(DemandTestSignUpRecord record, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(record);

        await using var connection = await dataSource.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        await using var command = connection.CreateCommand();
        command.CommandText = Statement;
        command.Parameters.AddWithValue("@experimentKey", record.ExperimentKey);
        command.Parameters.AddWithValue("@armKey", record.ArmKey);
        command.Parameters.AddWithValue("@normalizedEmail", record.NormalizedEmail);
        command.Parameters.AddWithValue("@choiceKeys", (object?)record.ChoiceKeys ?? DBNull.Value);
        command.Parameters.AddWithValue("@pageType", record.PageType);
        command.Parameters.AddWithValue("@createdAtUtc", record.CreatedAtUtc);
        command.Parameters.AddWithValue("@deleteAfterUtc", record.DeleteAfterUtc);
        try
        {
            await command.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
            return true;
        }
        catch (MySqlException exception) when (exception.ErrorCode == MySqlErrorCode.DuplicateKeyEntry)
        {
            return false;
        }
    }
}
