#pragma warning disable IDE0130 // The namespace is the project name plus the area folder (DAT conventions, rule 1).
using System.Globalization;
using Microsoft.Extensions.Logging;
using MySqlConnector;

namespace VirtualEconomyIndex.Data.Writers;

/// <summary>
/// <see cref="IHourlyRollupWriter"/> with one parameterised statement per method through the singleton
/// <see cref="MySqlDataSource"/> (DAT conventions, rule 8). Every value column is recomputed on a duplicate key, so running
/// a method twice with the same input leaves the same rows.
/// </summary>
internal sealed partial class HourlyRollupWriter(
    MySqlDataSource dataSource,
    TimeProvider timeProvider,
    ILogger<HourlyRollupWriter> logger) : IHourlyRollupWriter
{
    /// <summary>Largest value of the <c>SMALLINT</c> column <c>observation_count</c>.</summary>
    public const int ObservationCountMaximum = short.MaxValue;

    /// <summary>
    /// One upsert over the observations of the range (data model section 3, "Hourly rollup"). The window functions run over
    /// each (variant, marketplace, hour): the open is the first priced observation (unpriced rows sort last), the close
    /// price and quantity are those of the last observation, so a delisting closes with a null price. The final
    /// <c>SELECT</c> keeps one row per series and hour and has no <c>GROUP BY</c>, so the update clause may name its columns.
    /// The index on the time also holds the variant, so a range of variants reads only its own rows of the hour.
    /// </summary>
    private const string RollUpStatement = """
        INSERT INTO price_rollups_hourly
            (variant_identifier, marketplace_identifier, bucket_start_utc, open_price, high_price, low_price, close_price, close_quantity, observation_count)
        WITH bucketed_observations AS (
            SELECT
                variant_identifier,
                marketplace_identifier,
                TIMESTAMP(DATE(observed_at_utc), MAKETIME(HOUR(observed_at_utc), 0, 0)) AS bucket_start_utc,
                observed_at_utc,
                price,
                quantity
            FROM price_observations FORCE INDEX (ix_price_observations_observed_at_utc)
            WHERE observed_at_utc >= @fromHourUtc AND observed_at_utc < @toHourExclusiveUtc
                AND variant_identifier BETWEEN @firstVariant AND @lastVariant
        ),
        ranked_observations AS (
            SELECT
                variant_identifier,
                marketplace_identifier,
                bucket_start_utc,
                FIRST_VALUE(price) OVER (
                    PARTITION BY variant_identifier, marketplace_identifier, bucket_start_utc
                    ORDER BY price IS NULL, observed_at_utc) AS first_price,
                MAX(price) OVER series_hour AS maximum_price,
                MIN(price) OVER series_hour AS minimum_price,
                COUNT(*) OVER series_hour AS observation_total,
                price AS last_price,
                quantity AS last_quantity,
                ROW_NUMBER() OVER (
                    PARTITION BY variant_identifier, marketplace_identifier, bucket_start_utc
                    ORDER BY observed_at_utc DESC) AS position_from_last
            FROM bucketed_observations
            WINDOW series_hour AS (PARTITION BY variant_identifier, marketplace_identifier, bucket_start_utc)
        )
        SELECT
            rollup.variant_identifier,
            rollup.marketplace_identifier,
            rollup.bucket_start_utc,
            rollup.first_price,
            rollup.maximum_price,
            rollup.minimum_price,
            rollup.last_price,
            rollup.last_quantity,
            LEAST(rollup.observation_total, @observationCountMaximum) AS capped_observation_count
        FROM ranked_observations AS rollup
        WHERE rollup.position_from_last = 1
        ON DUPLICATE KEY UPDATE
            open_price = rollup.first_price,
            high_price = rollup.maximum_price,
            low_price = rollup.minimum_price,
            close_price = rollup.last_price,
            close_quantity = rollup.last_quantity,
            observation_count = LEAST(rollup.observation_total, @observationCountMaximum)
        """;

    /// <summary>
    /// One upsert of the reference prices that changed in the range, each at the hour of its change (data model section 2.2,
    /// <c>reference_price_hourly</c>: written only when the price changed in the hour).
    /// </summary>
    private const string SnapshotStatement = """
        INSERT INTO reference_price_hourly (variant_identifier, bucket_start_utc, price, marketplace_count, total_quantity)
        SELECT current_price.variant_identifier, CAST(DATE_FORMAT(current_price.price_changed_at_utc, '%Y-%m-%d %H:00:00') AS DATETIME), current_price.price, current_price.marketplace_count, current_price.total_quantity
        FROM reference_prices AS current_price
        WHERE current_price.price_changed_at_utc >= @fromHourUtc
            AND current_price.price_changed_at_utc < @toHourExclusiveUtc
            AND current_price.variant_identifier BETWEEN @firstVariant AND @lastVariant
        ON DUPLICATE KEY UPDATE
            price = current_price.price,
            marketplace_count = current_price.marketplace_count,
            total_quantity = current_price.total_quantity
        """;

    public async Task<int> ReadLastVariantAsync(CancellationToken cancellationToken)
    {
        await using var connection = await dataSource.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        await using var command = connection.CreateCommand();
        command.CommandText = "SELECT COALESCE(MAX(identifier), 0) FROM item_variants";
        return Convert.ToInt32(await command.ExecuteScalarAsync(cancellationToken).ConfigureAwait(false), CultureInfo.InvariantCulture);
    }

    public async Task<int> RollUpAsync(DateTime fromHourUtc, DateTime toHourExclusiveUtc, int firstVariant, int lastVariant, CancellationToken cancellationToken)
    {
        RequireWholeHour(fromHourUtc, nameof(fromHourUtc));
        RequireWholeHour(toHourExclusiveUtc, nameof(toHourExclusiveUtc));
        if (toHourExclusiveUtc <= fromHourUtc)
        {
            throw new ArgumentOutOfRangeException(
                nameof(toHourExclusiveUtc),
                toHourExclusiveUtc,
                "The end of the range must be later than its start.");
        }

        var startedAt = timeProvider.GetTimestamp();
        int affectedRows;
        await using (var connection = await dataSource.OpenConnectionAsync(cancellationToken).ConfigureAwait(false))
        await using (var command = connection.CreateCommand())
        {
            command.CommandText = RollUpStatement;
            command.Parameters.AddWithValue("@fromHourUtc", fromHourUtc);
            command.Parameters.AddWithValue("@toHourExclusiveUtc", toHourExclusiveUtc);
            command.Parameters.AddWithValue("@firstVariant", firstVariant);
            command.Parameters.AddWithValue("@lastVariant", lastVariant);
            command.Parameters.AddWithValue("@observationCountMaximum", ObservationCountMaximum);
            affectedRows = await command.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
        }

        var durationMilliseconds = timeProvider.GetElapsedTime(startedAt).TotalMilliseconds;
        LogRolledUp(logger, fromHourUtc, toHourExclusiveUtc, affectedRows, durationMilliseconds);
        return affectedRows;
    }

    public async Task<int> SnapshotReferencePricesAsync(DateTime fromHourUtc, DateTime toHourExclusiveUtc, int firstVariant, int lastVariant, CancellationToken cancellationToken)
    {
        RequireWholeHour(fromHourUtc, nameof(fromHourUtc));
        RequireWholeHour(toHourExclusiveUtc, nameof(toHourExclusiveUtc));

        var startedAt = timeProvider.GetTimestamp();
        int affectedRows;
        await using (var connection = await dataSource.OpenConnectionAsync(cancellationToken).ConfigureAwait(false))
        await using (var command = connection.CreateCommand())
        {
            command.CommandText = SnapshotStatement;
            command.Parameters.AddWithValue("@fromHourUtc", fromHourUtc);
            command.Parameters.AddWithValue("@toHourExclusiveUtc", toHourExclusiveUtc);
            command.Parameters.AddWithValue("@firstVariant", firstVariant);
            command.Parameters.AddWithValue("@lastVariant", lastVariant);
            affectedRows = await command.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
        }

        var durationMilliseconds = timeProvider.GetElapsedTime(startedAt).TotalMilliseconds;
        LogSnapshotWritten(logger, fromHourUtc, toHourExclusiveUtc, affectedRows, durationMilliseconds);
        return affectedRows;
    }

    private static void RequireWholeHour(DateTime value, string parameterName)
    {
        if (value.Kind == DateTimeKind.Local)
        {
            throw new ArgumentOutOfRangeException(parameterName, value, "The time must be in Coordinated Universal Time.");
        }

        if (value.Ticks % TimeSpan.TicksPerHour != 0)
        {
            throw new ArgumentOutOfRangeException(parameterName, value, "The time must be a whole hour.");
        }
    }

    [LoggerMessage(
        EventId = 1,
        Level = LogLevel.Information,
        Message = "Hourly rollup of {FromHourUtc:u} to {ToHourExclusiveUtc:u}: {AffectedRows} rows affected in {DurationMilliseconds:F0} ms.")]
    private static partial void LogRolledUp(
        ILogger logger,
        DateTime fromHourUtc,
        DateTime toHourExclusiveUtc,
        int affectedRows,
        double durationMilliseconds);

    [LoggerMessage(
        EventId = 2,
        Level = LogLevel.Information,
        Message = "Hourly reference price snapshot of {FromHourUtc:u} to {ToHourExclusiveUtc:u}: {AffectedRows} rows affected in {DurationMilliseconds:F0} ms.")]
    private static partial void LogSnapshotWritten(ILogger logger, DateTime fromHourUtc, DateTime toHourExclusiveUtc, int affectedRows, double durationMilliseconds);
}
