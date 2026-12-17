using Microsoft.Extensions.DependencyInjection;
using MySqlConnector;

namespace VirtualEconomyIndex.Data.Composition.Hosting;

/// <summary>
/// Writes an entry with one short parameterised <c>INSERT</c> through the singleton <see cref="MySqlDataSource"/>
/// (architecture sections 2.4 and 9.7). The data source is resolved at the first write, so a missing connection string
/// or a missing table is a failed write that the provider counts, never a failure at start.
/// </summary>
public sealed class MySqlApplicationLogWriter(IServiceProvider services) : IApplicationLogWriter
{
    /// <summary>Longest value of a <c>VARCHAR(200)</c> column (<c>category</c>).</summary>
    public const int CategoryMaximumLength = 200;

    /// <summary>Longest value of a <c>VARCHAR(100)</c> column (<c>trace_identifier</c>, <c>job_name</c>, <c>connector_name</c>).</summary>
    public const int ShortTextMaximumLength = 100;

    /// <summary>Longest value of a <c>VARCHAR(16)</c> column (<c>level</c>).</summary>
    public const int LevelMaximumLength = 16;

    /// <summary>
    /// Longest value written to a <c>TEXT</c> column (<c>message</c>, <c>exception_text</c>): <c>TEXT</c> holds 65,535 bytes,
    /// and a <c>utf8mb4</c> character takes up to 4 bytes.
    /// </summary>
    public const int LongTextMaximumLength = 16_000;

    private const string InsertStatement =
        "INSERT INTO application_log (logged_at_utc, level, category, message, exception_text, trace_identifier, job_name, job_run_identifier, connector_name) "
        + "VALUES (@loggedAtUtc, @level, @category, @message, @exceptionText, @traceIdentifier, @jobName, @jobRunIdentifier, @connectorName)";

    public async Task WriteAsync(ApplicationLogEntry entry, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(entry);

        var dataSource = services.GetRequiredService<MySqlDataSource>();
        await using var connection = await dataSource.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        await using var command = connection.CreateCommand();
        command.CommandText = InsertStatement;
        command.Parameters.AddWithValue("@loggedAtUtc", entry.LoggedAtUtc);
        command.Parameters.AddWithValue("@level", Truncate(entry.Level, LevelMaximumLength));
        command.Parameters.AddWithValue("@category", Truncate(entry.Category, CategoryMaximumLength));
        command.Parameters.AddWithValue("@message", Truncate(entry.Message, LongTextMaximumLength));
        command.Parameters.AddWithValue("@exceptionText", (object?)Truncate(entry.ExceptionText, LongTextMaximumLength) ?? DBNull.Value);
        command.Parameters.AddWithValue("@traceIdentifier", (object?)Truncate(entry.TraceIdentifier, ShortTextMaximumLength) ?? DBNull.Value);
        command.Parameters.AddWithValue("@jobName", (object?)Truncate(entry.JobName, ShortTextMaximumLength) ?? DBNull.Value);
        command.Parameters.AddWithValue("@jobRunIdentifier", (object?)entry.JobRunIdentifier ?? DBNull.Value);
        command.Parameters.AddWithValue("@connectorName", (object?)Truncate(entry.ConnectorName, ShortTextMaximumLength) ?? DBNull.Value);
        await command.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
    }

    private static string? Truncate(string? value, int maximumLength)
    {
        return value is null || value.Length <= maximumLength ? value : value[..maximumLength];
    }
}
