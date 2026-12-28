using Microsoft.Extensions.Logging;
using MySqlConnector;

#pragma warning disable IDE0130 // Namespace is the project plus the area folder only (task convention 1).
namespace VirtualEconomyIndex.Data.Writers;
#pragma warning restore IDE0130

/// <summary>
/// One set-based <c>INSERT ... SELECT ... ON DUPLICATE KEY UPDATE</c> from <c>price_rollups_hourly</c> into
/// <c>price_rollups_daily</c>. Per (variant, marketplace, day): open of the first hour that has one, highest high,
/// lowest low, close and close quantity of the last hour of the day (null after a delisting), and the sum of the
/// observation counts capped at the largest <c>SMALLINT</c>. It covers a range of variants, because one statement for all of them
/// takes longer on the live server than a statement may.
/// </summary>
internal sealed partial class DailyRollupWriter(
    MySqlDataSource dataSource,
    TimeProvider timeProvider,
    ILogger<DailyRollupWriter> logger) : IDailyRollupWriter
{
    /// <summary>The largest value of the <c>observation_count</c> column, which is a <c>SMALLINT</c>.</summary>
    internal const int ObservationCountMaximum = short.MaxValue;

    internal const string Statement = """
        INSERT INTO price_rollups_daily
            (variant_identifier, marketplace_identifier, bucket_date, open_price, high_price, low_price, close_price, close_quantity, observation_count)
        SELECT computed.variant_identifier, computed.marketplace_identifier, computed.bucket_date, computed.open_price,
               computed.high_price, computed.low_price, computed.close_price, computed.close_quantity, computed.observation_count
        FROM (
            SELECT ranked.variant_identifier AS variant_identifier,
                   ranked.marketplace_identifier AS marketplace_identifier,
                   ranked.bucket_date AS bucket_date,
                   MAX(CASE WHEN ranked.open_rank = 1 THEN ranked.open_price END) AS open_price,
                   MAX(ranked.high_price) AS high_price,
                   MIN(ranked.low_price) AS low_price,
                   MAX(CASE WHEN ranked.close_rank = 1 THEN ranked.close_price END) AS close_price,
                   MAX(CASE WHEN ranked.close_rank = 1 THEN ranked.close_quantity END) AS close_quantity,
                   LEAST(SUM(ranked.observation_count), @observationCountMaximum) AS observation_count
            FROM (
                SELECT hourly.variant_identifier, hourly.marketplace_identifier,
                       DATE(hourly.bucket_start_utc) AS bucket_date,
                       hourly.open_price, hourly.high_price, hourly.low_price, hourly.close_price, hourly.close_quantity,
                       hourly.observation_count,
                       ROW_NUMBER() OVER (
                           PARTITION BY hourly.variant_identifier, hourly.marketplace_identifier, DATE(hourly.bucket_start_utc)
                           ORDER BY (hourly.open_price IS NULL), hourly.bucket_start_utc) AS open_rank,
                       ROW_NUMBER() OVER (
                           PARTITION BY hourly.variant_identifier, hourly.marketplace_identifier, DATE(hourly.bucket_start_utc)
                           ORDER BY hourly.bucket_start_utc DESC) AS close_rank
                FROM price_rollups_hourly AS hourly
                WHERE hourly.bucket_start_utc >= @fromUtc AND hourly.bucket_start_utc < @toExclusiveUtc
                    AND hourly.variant_identifier BETWEEN @firstVariant AND @lastVariant
            ) AS ranked
            GROUP BY ranked.variant_identifier, ranked.marketplace_identifier, ranked.bucket_date
        ) AS computed
        ON DUPLICATE KEY UPDATE
            open_price = computed.open_price,
            high_price = computed.high_price,
            low_price = computed.low_price,
            close_price = computed.close_price,
            close_quantity = computed.close_quantity,
            observation_count = computed.observation_count
        """;

    public async Task<int> RollUpAsync(DateOnly fromDate, DateOnly toDateInclusive, int firstVariant, int lastVariant, CancellationToken cancellationToken)
    {
        if (toDateInclusive < fromDate)
        {
            throw new ArgumentOutOfRangeException(
                nameof(toDateInclusive),
                toDateInclusive,
                "The last date must not be before the first date.");
        }

        var fromUtc = fromDate.ToDateTime(TimeOnly.MinValue);
        var toExclusiveUtc = toDateInclusive.AddDays(1).ToDateTime(TimeOnly.MinValue);

        var startedAt = timeProvider.GetTimestamp();
        await using var connection = await dataSource.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        await using var command = connection.CreateCommand();
        command.CommandText = Statement;
        command.Parameters.AddWithValue("@fromUtc", fromUtc);
        command.Parameters.AddWithValue("@toExclusiveUtc", toExclusiveUtc);
        command.Parameters.AddWithValue("@firstVariant", firstVariant);
        command.Parameters.AddWithValue("@lastVariant", lastVariant);
        command.Parameters.AddWithValue("@observationCountMaximum", ObservationCountMaximum);
        var affectedRows = await command.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);

        var elapsed = timeProvider.GetElapsedTime(startedAt);
        LogRolledUp(logger, fromDate, toDateInclusive, affectedRows, elapsed);
        return affectedRows;
    }

    [LoggerMessage(
        Level = LogLevel.Information,
        Message = "Daily rollup from {FromDate} to {ToDate} affected {AffectedRows} rows in {Elapsed}.")]
    private static partial void LogRolledUp(ILogger logger, DateOnly fromDate, DateOnly toDate, int affectedRows, TimeSpan elapsed);
}
