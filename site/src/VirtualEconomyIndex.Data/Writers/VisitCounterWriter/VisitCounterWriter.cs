using Microsoft.Extensions.Logging;
using MySqlConnector;

#pragma warning disable IDE0130 // Namespace is the project plus the area folder only (task convention 1).
namespace VirtualEconomyIndex.Data.Writers;
#pragma warning restore IDE0130

/// <summary>
/// Adds visits to <c>visit_counters</c> with one <c>INSERT ... ON DUPLICATE KEY UPDATE</c> statement per call. A row is
/// created for a new day and source key; an existing row is increased by the count.
/// </summary>
internal sealed partial class VisitCounterWriter(
    MySqlDataSource dataSource,
    ILogger<VisitCounterWriter> logger) : IVisitCounterWriter
{
    /// <summary>The longest source key; the column is <c>VARCHAR(255)</c>.</summary>
    internal const int SourceKeyMaximumLength = 255;

    internal const string Statement = """
        INSERT INTO visit_counters (visit_date, source_key, visit_count)
        VALUES (@visitDate, @sourceKey, @count)
        ON DUPLICATE KEY UPDATE visit_count = visit_count + @count
        """;

    public Task IncrementAsync(DateOnly visitDate, string sourceKey, CancellationToken cancellationToken)
    {
        ValidateSourceKey(sourceKey);
        return WriteAsync(visitDate, sourceKey, 1, cancellationToken);
    }

    public Task AddAsync(DateOnly visitDate, string sourceKey, long count, CancellationToken cancellationToken)
    {
        ValidateSourceKey(sourceKey);
        if (count < 1)
        {
            return Task.CompletedTask;
        }

        return WriteAsync(visitDate, sourceKey, count, cancellationToken);
    }

    private static void ValidateSourceKey(string sourceKey)
    {
        ArgumentNullException.ThrowIfNull(sourceKey);
        if (sourceKey.Length == 0)
        {
            throw new ArgumentException("The source key must not be empty.", nameof(sourceKey));
        }

        if (sourceKey.Length > SourceKeyMaximumLength)
        {
            throw new ArgumentException(
                $"The source key must not be longer than {SourceKeyMaximumLength} characters.",
                nameof(sourceKey));
        }
    }

    private async Task WriteAsync(DateOnly visitDate, string sourceKey, long count, CancellationToken cancellationToken)
    {
        await using var connection = await dataSource.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        await using var command = connection.CreateCommand();
        command.CommandText = Statement;
        command.Parameters.AddWithValue("@visitDate", visitDate.ToDateTime(TimeOnly.MinValue));
        command.Parameters.AddWithValue("@sourceKey", sourceKey);
        command.Parameters.AddWithValue("@count", count);
        await command.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);

        LogWritten(logger, sourceKey, count);
    }

    [LoggerMessage(
        Level = LogLevel.Trace,
        Message = "Visit counter for source {SourceKey} increased by {Count}.")]
    private static partial void LogWritten(ILogger logger, string sourceKey, long count);
}
