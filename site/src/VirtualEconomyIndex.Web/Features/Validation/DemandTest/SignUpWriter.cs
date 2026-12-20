using MySqlConnector;

namespace VirtualEconomyIndex.Web.Features.Validation.DemandTest;

/// <summary>
/// One parameterised <c>INSERT IGNORE</c>: the unique key <c>(experiment_key, normalized_email)</c> turns a repeated
/// sign-up into zero affected rows. Every value is checked for length before it gets here.
/// </summary>
public sealed class SignUpWriter(MySqlDataSource dataSource) : ISignUpWriter
{
    public const string Statement =
        "INSERT IGNORE INTO validation_sign_ups " +
        "(experiment_key, arm_key, normalized_email, choice_keys, page_type, created_at_utc, notified_at_utc, delete_after_utc) " +
        "VALUES (@experimentKey, @armKey, @normalizedEmail, @choiceKeys, @pageType, @createdAtUtc, NULL, @deleteAfterUtc)";

    public async Task<bool> InsertAsync(SignUpRequest request, DateTime createdAtUtc, DateTime deleteAfterUtc, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);

        await using var connection = await dataSource.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        await using var command = connection.CreateCommand();
        command.CommandText = Statement;
        command.Parameters.AddWithValue("@experimentKey", request.ExperimentKey);
        command.Parameters.AddWithValue("@armKey", request.ArmKey);
        command.Parameters.AddWithValue("@normalizedEmail", request.NormalizedEmail);
        command.Parameters.AddWithValue("@choiceKeys", (object?)request.ChoiceKeys ?? DBNull.Value);
        command.Parameters.AddWithValue("@pageType", request.PageType);
        command.Parameters.AddWithValue("@createdAtUtc", createdAtUtc);
        command.Parameters.AddWithValue("@deleteAfterUtc", deleteAfterUtc);
        var inserted = await command.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
        return inserted > 0;
    }
}
