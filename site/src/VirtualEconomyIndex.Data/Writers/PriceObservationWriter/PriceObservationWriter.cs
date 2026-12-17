using System.Text;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using MySqlConnector;

namespace VirtualEconomyIndex.Data.Writers;

internal sealed partial class PriceObservationWriter(
    MySqlDataSource dataSource,
    TimeProvider timeProvider,
    ILogger<PriceObservationWriter> logger,
    IOptions<PriceObservationWriterOptions> options) : IPriceObservationWriter
{
    private const string InsertPrefix =
        "INSERT INTO price_observations (variant_identifier, marketplace_identifier, observed_at_utc, price, quantity) VALUES ";

    // A duplicate primary key changes nothing (TECH-3).
    private const string InsertSuffix = " ON DUPLICATE KEY UPDATE price = price";

    private readonly Lazy<string> affectedRowsConnectionString = new(() =>
        new MySqlConnectionStringBuilder(dataSource.ConnectionString) { UseAffectedRows = true }.ConnectionString);

    public async Task<int> WriteAsync(IReadOnlyCollection<PriceObservationRow> rows, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(rows);

        if (rows.Count == 0)
        {
            return 0;
        }

        foreach (var row in rows)
        {
            Validate(row);
        }

        var rowsPerStatement = options.Value.BulkInsertRowsPerStatement;
        var started = timeProvider.GetTimestamp();
        var inserted = 0;
        var statementCount = 0;

        // Rows affected must mean "rows changed": with the default "found rows" a duplicate key would count as 1.
        await using var connection = new MySqlConnection(affectedRowsConnectionString.Value);
        await connection.OpenAsync(cancellationToken);
        await using var transaction = await connection.BeginTransactionAsync(cancellationToken);

        foreach (var chunk in rows.Chunk(rowsPerStatement))
        {
            await using var command = BuildCommand(connection, transaction, chunk);
            inserted += await command.ExecuteNonQueryAsync(cancellationToken);
            statementCount++;
        }

        await transaction.CommitAsync(cancellationToken);

        var elapsed = timeProvider.GetElapsedTime(started);
        LogWritten(logger, rows.Count, inserted, statementCount, elapsed.TotalMilliseconds);
        return inserted;
    }

    private static void Validate(PriceObservationRow row)
    {
        if (row.ObservedAtUtc.Kind != DateTimeKind.Utc)
        {
            throw new ArgumentException("ObservedAtUtc must have DateTimeKind.Utc.", nameof(row));
        }

        if (row.ObservedAtUtc.Ticks % TimeSpan.TicksPerSecond != 0)
        {
            throw new ArgumentException("ObservedAtUtc must not have a fraction of a second (the column is DATETIME(0)).", nameof(row));
        }
    }

    private static MySqlCommand BuildCommand(MySqlConnection connection, MySqlTransaction transaction, PriceObservationRow[] chunk)
    {
        var text = new StringBuilder(InsertPrefix, InsertPrefix.Length + (chunk.Length * 40) + InsertSuffix.Length);
        var command = new MySqlCommand { Connection = connection, Transaction = transaction };

        for (var position = 0; position < chunk.Length; position++)
        {
            var row = chunk[position];
            if (position > 0)
            {
                text.Append(", ");
            }

            text.Append("(@v").Append(position)
                .Append(", @m").Append(position)
                .Append(", @o").Append(position)
                .Append(", @p").Append(position)
                .Append(", @q").Append(position)
                .Append(')');

            command.Parameters.Add(new MySqlParameter("@v" + position, MySqlDbType.Int32) { Value = row.VariantIdentifier });
            command.Parameters.Add(new MySqlParameter("@m" + position, MySqlDbType.Int16) { Value = row.MarketplaceIdentifier });
            command.Parameters.Add(new MySqlParameter("@o" + position, MySqlDbType.DateTime) { Value = row.ObservedAtUtc });
            command.Parameters.Add(new MySqlParameter("@p" + position, MySqlDbType.NewDecimal) { Value = (object?)row.Price ?? DBNull.Value });
            command.Parameters.Add(new MySqlParameter("@q" + position, MySqlDbType.Int32) { Value = (object?)row.Quantity ?? DBNull.Value });
        }

        text.Append(InsertSuffix);
#pragma warning disable CA2100 // Only parameter names and constants are concatenated; every value is a parameter.
        command.CommandText = text.ToString();
#pragma warning restore CA2100
        return command;
    }

    [LoggerMessage(Level = LogLevel.Debug, Message = "Price observation writer: {RowCount} rows offered, {InsertedCount} inserted, {StatementCount} statements, {DurationMilliseconds} ms.")]
    private static partial void LogWritten(ILogger logger, int rowCount, int insertedCount, int statementCount, double durationMilliseconds);
}
