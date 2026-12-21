using System.Globalization;
using System.Text;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using MySqlConnector;
using VirtualEconomyIndex.Domain.SourceHistory;

#pragma warning disable IDE0130 // Namespace is the project plus the area folder only (task convention 1).
namespace VirtualEconomyIndex.Data.Writers;
#pragma warning restore IDE0130

/// <summary>Raw-SQL implementation through <see cref="MySqlDataSource"/> (architecture section 2.4). It reads no clock.</summary>
internal sealed partial class SourceHistoryWriter(
    MySqlDataSource dataSource,
    IOptions<SourceHistoryWriterOptions> options,
    ILogger<SourceHistoryWriter> logger) : ISourceHistoryWriter
{
    private const int DailyParameterCount = 8;
    private const int StatisticParameterCount = 10;

    private const string DailyPrefix =
        "INSERT INTO source_price_daily (variant_identifier, source_name, price_date, price_kind, price_amount, "
        + "currency_code, volume, imported_at_utc) VALUES ";

    private const string DailySuffix =
        " AS incoming ON DUPLICATE KEY UPDATE "
        + "price_amount = incoming.price_amount, currency_code = incoming.currency_code, "
        + "volume = incoming.volume, imported_at_utc = incoming.imported_at_utc";

    private const string StatisticPrefix =
        "INSERT INTO source_sales_statistics (variant_identifier, source_name, window_days, minimum_price, maximum_price, "
        + "average_price, median_price, volume, currency_code, observed_at_utc) VALUES ";

    private const string StatisticSuffix =
        " AS incoming ON DUPLICATE KEY UPDATE "
        + "minimum_price = incoming.minimum_price, maximum_price = incoming.maximum_price, "
        + "average_price = incoming.average_price, median_price = incoming.median_price, "
        + "volume = incoming.volume, currency_code = incoming.currency_code, observed_at_utc = incoming.observed_at_utc";

    public async Task UpsertDailyAsync(IReadOnlyList<SourcePriceDaily> rows, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(rows);
        if (rows.Count == 0)
        {
            return;
        }

        var statementCount = await WriteBatchesAsync(
            rows,
            DailyPrefix,
            DailySuffix,
            DailyParameterCount,
            static (command, prefix, row) =>
            {
                command.Parameters.AddWithValue(prefix + "0", row.VariantIdentifier);
                command.Parameters.AddWithValue(prefix + "1", row.SourceName);
                command.Parameters.AddWithValue(prefix + "2", row.PriceDate.ToDateTime(TimeOnly.MinValue));
                command.Parameters.AddWithValue(prefix + "3", row.PriceKind.ToString());
                command.Parameters.AddWithValue(prefix + "4", row.PriceAmount);
                command.Parameters.AddWithValue(prefix + "5", row.CurrencyCode);
                command.Parameters.AddWithValue(prefix + "6", row.Volume.HasValue ? row.Volume.Value : DBNull.Value);
                command.Parameters.AddWithValue(prefix + "7", row.ImportedAtUtc);
            },
            cancellationToken).ConfigureAwait(false);
        LogDailyWritten(rows.Count, statementCount);
    }

    public async Task UpsertStatisticsAsync(IReadOnlyList<SourceSalesStatistic> rows, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(rows);
        if (rows.Count == 0)
        {
            return;
        }

        var statementCount = await WriteBatchesAsync(
            rows,
            StatisticPrefix,
            StatisticSuffix,
            StatisticParameterCount,
            static (command, prefix, row) =>
            {
                command.Parameters.AddWithValue(prefix + "0", row.VariantIdentifier);
                command.Parameters.AddWithValue(prefix + "1", row.SourceName);
                command.Parameters.AddWithValue(prefix + "2", row.WindowDays);
                command.Parameters.AddWithValue(prefix + "3", row.MinimumPrice.HasValue ? row.MinimumPrice.Value : DBNull.Value);
                command.Parameters.AddWithValue(prefix + "4", row.MaximumPrice.HasValue ? row.MaximumPrice.Value : DBNull.Value);
                command.Parameters.AddWithValue(prefix + "5", row.AveragePrice.HasValue ? row.AveragePrice.Value : DBNull.Value);
                command.Parameters.AddWithValue(prefix + "6", row.MedianPrice.HasValue ? row.MedianPrice.Value : DBNull.Value);
                command.Parameters.AddWithValue(prefix + "7", row.Volume);
                command.Parameters.AddWithValue(prefix + "8", row.CurrencyCode);
                command.Parameters.AddWithValue(prefix + "9", row.ObservedAtUtc);
            },
            cancellationToken).ConfigureAwait(false);
        LogStatisticsWritten(rows.Count, statementCount);
    }

    public async Task<IReadOnlyDictionary<string, long>> GetVariantIdentifiersAsync(
        string gameSlug,
        IReadOnlyCollection<string> marketHashNames,
        CancellationToken cancellationToken)
    {
        ArgumentException.ThrowIfNullOrEmpty(gameSlug);
        ArgumentNullException.ThrowIfNull(marketHashNames);
        var identifiers = new Dictionary<string, long>(StringComparer.Ordinal);
        if (marketHashNames.Count == 0)
        {
            return identifiers;
        }

        var distinctNames = marketHashNames.Distinct(StringComparer.Ordinal).ToArray();
        await using var connection = await dataSource.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        foreach (var batch in distinctNames.Chunk(options.Value.BulkInsertRowsPerStatement))
        {
            await using var command = connection.CreateCommand();
            var builder = new StringBuilder(
                "SELECT variant.market_hash_name, variant.identifier FROM item_variants AS variant "
                + "JOIN games AS game ON game.identifier = variant.game_identifier "
                + "WHERE game.slug = @gameSlug AND variant.market_hash_name IN (");
            command.Parameters.AddWithValue("@gameSlug", gameSlug);
            for (var index = 0; index < batch.Length; index++)
            {
                var name = string.Create(CultureInfo.InvariantCulture, $"@name{index}");
                builder.Append(index == 0 ? string.Empty : ", ").Append(name);
                command.Parameters.AddWithValue(name, batch[index]);
            }

#pragma warning disable CA2100 // The text holds only fixed SQL and generated parameter names; every value is a parameter.
            command.CommandText = builder.Append(')').ToString();
#pragma warning restore CA2100
            await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
            while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
            {
                identifiers[reader.GetString(0)] = reader.GetInt64(1);
            }
        }

        LogVariantsFound(distinctNames.Length, identifiers.Count);
        return identifiers;
    }

    private async Task<int> WriteBatchesAsync<TRow>(
        IReadOnlyList<TRow> rows,
        string prefix,
        string suffix,
        int parametersPerRow,
        Action<MySqlCommand, string, TRow> addParameters,
        CancellationToken cancellationToken)
    {
        var statementCount = 0;
        await using var connection = await dataSource.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        foreach (var batch in rows.Chunk(options.Value.BulkInsertRowsPerStatement))
        {
            await using var transaction = await connection.BeginTransactionAsync(cancellationToken).ConfigureAwait(false);
            await using var command = connection.CreateCommand();
            command.Transaction = transaction;
#pragma warning disable CA2100 // The text holds only fixed SQL and generated parameter names; every value is a parameter.
            command.CommandText = BuildStatement(prefix, suffix, batch.Length, parametersPerRow);
#pragma warning restore CA2100
            for (var rowIndex = 0; rowIndex < batch.Length; rowIndex++)
            {
                addParameters(command, string.Create(CultureInfo.InvariantCulture, $"@p{rowIndex}_"), batch[rowIndex]);
            }

            await command.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
            await transaction.CommitAsync(cancellationToken).ConfigureAwait(false);
            statementCount++;
        }

        return statementCount;
    }

    private static string BuildStatement(string prefix, string suffix, int rowCount, int parametersPerRow)
    {
        var builder = new StringBuilder(prefix, prefix.Length + suffix.Length + (rowCount * 12 * parametersPerRow));
        for (var rowIndex = 0; rowIndex < rowCount; rowIndex++)
        {
            builder.Append(rowIndex == 0 ? string.Empty : ", ").Append('(');
            for (var parameterIndex = 0; parameterIndex < parametersPerRow; parameterIndex++)
            {
                builder.Append(parameterIndex == 0 ? string.Empty : ", ")
                    .Append(string.Create(CultureInfo.InvariantCulture, $"@p{rowIndex}_{parameterIndex}"));
            }

            builder.Append(')');
        }

        return builder.Append(suffix).ToString();
    }

    [LoggerMessage(EventId = 1, Level = LogLevel.Debug, Message = "Wrote {RowCount} source price rows in {StatementCount} statements.")]
    private partial void LogDailyWritten(int rowCount, int statementCount);

    [LoggerMessage(EventId = 2, Level = LogLevel.Debug, Message = "Wrote {RowCount} source statistic rows in {StatementCount} statements.")]
    private partial void LogStatisticsWritten(int rowCount, int statementCount);

    [LoggerMessage(EventId = 3, Level = LogLevel.Debug, Message = "Found {FoundCount} of {NameCount} variants.")]
    private partial void LogVariantsFound(int nameCount, int foundCount);
}
