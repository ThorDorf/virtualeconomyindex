using MySqlConnector;

namespace VirtualEconomyIndex.Web.Features.Validation.Counter;

/// <summary>One parameterised <c>INSERT ... ON DUPLICATE KEY UPDATE</c> per event (table <c>validation_event_counts</c>).</summary>
public sealed class ValidationEventWriter(MySqlDataSource dataSource) : IValidationEventWriter
{
    public const string Statement =
        "INSERT INTO validation_event_counts (event_date, experiment_key, arm_key, event_name, event_count) " +
        "VALUES (@eventDate, @experimentKey, @armKey, @eventName, 1) " +
        "ON DUPLICATE KEY UPDATE event_count = event_count + 1";

    public async Task IncrementAsync(DateOnly eventDate, string experimentKey, string armKey, string eventName, CancellationToken cancellationToken)
    {
        await using var connection = await dataSource.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        await using var command = connection.CreateCommand();
        command.CommandText = Statement;
        command.Parameters.AddWithValue("@eventDate", eventDate.ToDateTime(TimeOnly.MinValue));
        command.Parameters.AddWithValue("@experimentKey", experimentKey);
        command.Parameters.AddWithValue("@armKey", armKey);
        command.Parameters.AddWithValue("@eventName", eventName);
        await command.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
    }
}
