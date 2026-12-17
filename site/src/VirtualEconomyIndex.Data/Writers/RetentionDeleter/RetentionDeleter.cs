using Microsoft.Extensions.Logging;
using MySqlConnector;

#pragma warning disable IDE0130
namespace VirtualEconomyIndex.Data.Writers;
#pragma warning restore IDE0130

/// <summary>
/// <see cref="IRetentionDeleter"/> with one parameterised <c>DELETE ... ORDER BY ... LIMIT</c> per call. Table and column
/// names come from the fixed map below and never from input.
/// </summary>
internal sealed partial class RetentionDeleter(
    MySqlDataSource dataSource,
    TimeProvider timeProvider,
    ILogger<RetentionDeleter> logger) : IRetentionDeleter
{
    private static readonly Dictionary<RetentionTable, (string TableName, string TimeColumnName)> Targets = new()
    {
        [RetentionTable.PriceObservations] = ("price_observations", "observed_at_utc"),
        [RetentionTable.PriceRollupsHourly] = ("price_rollups_hourly", "bucket_start_utc"),
        [RetentionTable.ReferencePriceHourly] = ("reference_price_hourly", "bucket_start_utc"),
    };

    /// <summary>The statement of <paramref name="table"/> with the parameters <c>@cutoff</c> and <c>@batchSize</c>.</summary>
    internal static string BuildStatement(RetentionTable table)
    {
        if (!Targets.TryGetValue(table, out var target))
        {
            throw new ArgumentOutOfRangeException(nameof(table), table, "The table is not subject to retention.");
        }

        return $"DELETE FROM {target.TableName} WHERE {target.TimeColumnName} < @cutoff ORDER BY {target.TimeColumnName} LIMIT @batchSize";
    }

    public async Task<int> DeleteBatchAsync(RetentionTable table, DateTime cutoffUtc, int batchSize, CancellationToken cancellationToken)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(batchSize);
        if (cutoffUtc.Kind != DateTimeKind.Utc)
        {
            throw new ArgumentException("The cutoff must be a Coordinated Universal Time value.", nameof(cutoffUtc));
        }

        var statement = BuildStatement(table);
        var startedAt = timeProvider.GetTimestamp();

        await using var connection = await dataSource.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        await using var transaction = await connection.BeginTransactionAsync(cancellationToken).ConfigureAwait(false);
#pragma warning disable CA2100 // The statement is built from the fixed table map, never from input.
        await using var command = new MySqlCommand(statement, connection, transaction);
#pragma warning restore CA2100
        command.Parameters.AddWithValue("@cutoff", cutoffUtc);
        command.Parameters.AddWithValue("@batchSize", batchSize);
        var deletedCount = await command.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
        await transaction.CommitAsync(cancellationToken).ConfigureAwait(false);

        var elapsedMilliseconds = timeProvider.GetElapsedTime(startedAt).TotalMilliseconds;
        LogBatchDeleted(logger, table, deletedCount, elapsedMilliseconds);
        return deletedCount;
    }

    [LoggerMessage(Level = LogLevel.Debug, Message = "Retention deleted {DeletedCount} rows of {Table} in {ElapsedMilliseconds} ms (1 statement).")]
    private static partial void LogBatchDeleted(ILogger logger, RetentionTable table, int deletedCount, double elapsedMilliseconds);
}
