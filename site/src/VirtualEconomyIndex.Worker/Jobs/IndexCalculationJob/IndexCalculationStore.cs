using MySqlConnector;
using VirtualEconomyIndex.Domain.Indexes;

namespace VirtualEconomyIndex.Worker.Jobs.IndexCalculationJob;

/// <summary>
/// <see cref="IIndexCalculationStore"/> with parameterised statements through the singleton <see cref="MySqlDataSource"/> (rule 4).
/// </summary>
internal sealed class IndexCalculationStore(MySqlDataSource dataSource) : IIndexCalculationStore
{
    private const string LiveIndexesStatement = """
        SELECT market_index.identifier, market_index.slug, market_index.configuration_key, market_index.divisor
        FROM indexes AS market_index
        WHERE market_index.status = @liveStatus
        ORDER BY market_index.identifier
        """;

    /// <summary>The newest two daily closes before the as-of date, whose own close is still the current price, for each current constituent.</summary>
    private const string ConstituentPricesStatement = """
        SELECT constituent.variant_identifier, constituent.units, constituent.weight, current_price.price,
            latest_close.close_price, latest_close.price_date,
            (SELECT earlier.close_price FROM reference_price_daily AS earlier
                WHERE earlier.variant_identifier = constituent.variant_identifier AND earlier.price_date < latest_close.price_date AND earlier.close_price > 0
                ORDER BY earlier.price_date DESC LIMIT 1)
        FROM index_constituents AS constituent
        LEFT JOIN reference_prices AS current_price ON current_price.variant_identifier = constituent.variant_identifier
        LEFT JOIN LATERAL (
            SELECT daily.close_price, daily.price_date
            FROM reference_price_daily AS daily
            WHERE daily.variant_identifier = constituent.variant_identifier
                AND daily.price_date < @asOfDate
                AND daily.close_price > 0
            ORDER BY daily.price_date DESC
            LIMIT 1
        ) AS latest_close ON TRUE
        WHERE constituent.index_identifier = @indexIdentifier
            AND constituent.effective_to_date IS NULL
        ORDER BY constituent.position, constituent.variant_identifier
        """;

    /// <summary>The stored hourly row and the current value, read inside the write transaction to tell whether anything changes.</summary>
    private const string ReadStoredStatement = """
        SELECT hourly_value.value, hourly_value.coverage_percent, hourly_value.constituent_count, market_index.current_value
        FROM indexes AS market_index
        LEFT JOIN index_values AS hourly_value ON hourly_value.index_identifier = market_index.identifier
            AND hourly_value.granularity = @granularity
            AND hourly_value.period_start_utc = @periodStartUtc
        WHERE market_index.identifier = @indexIdentifier
        FOR UPDATE
        """;

    private const string UpsertValueStatement = """
        INSERT INTO index_values (index_identifier, granularity, period_start_utc, value, open_value, high_value, low_value,
            coverage_percent, constituent_count, is_final)
        VALUES (@indexIdentifier, @granularity, @periodStartUtc, @value, NULL, NULL, NULL, @coveragePercent, @constituentCount, 0)
        AS incoming
        ON DUPLICATE KEY UPDATE
            value = incoming.value,
            coverage_percent = incoming.coverage_percent,
            constituent_count = incoming.constituent_count
        """;

    private const string UpdateCurrentValueStatement = """
        UPDATE indexes
        SET current_value = @value, current_value_at_utc = @calculatedAtUtc
        WHERE identifier = @indexIdentifier
            AND (current_value_at_utc IS NULL OR current_value_at_utc <= @calculatedAtUtc)
        """;

    private const string DeleteDailyClosesStatement = """
        DELETE FROM index_values
        WHERE index_identifier = @indexIdentifier AND granularity = @granularity AND period_start_utc < @firstCloseDate
        """;

    private const string NewestFinalCloseStatement = """
        SELECT value FROM index_values
        WHERE index_identifier = @indexIdentifier AND granularity = @granularity AND is_final = 1
        ORDER BY period_start_utc DESC
        LIMIT 1
        """;

    private const string SetPreviousCloseStatement = """
        UPDATE indexes SET previous_close_value = @previousClose
        WHERE identifier = @indexIdentifier AND NOT (previous_close_value <=> @previousClose)
        """;

    public async Task<IReadOnlyList<LiveIndexRow>> ReadLiveIndexesAsync(CancellationToken cancellationToken)
    {
        await using var connection = await dataSource.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        await using var command = connection.CreateCommand();
        command.CommandText = LiveIndexesStatement;
        command.Parameters.AddWithValue("@liveStatus", nameof(IndexStatus.Live));

        var rows = new List<LiveIndexRow>();
        await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
        while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
        {
            rows.Add(new LiveIndexRow(reader.GetInt16(0), reader.GetString(1), reader.GetString(2), reader.GetDecimal(3)));
        }

        return rows;
    }

    public async Task<IReadOnlyList<ConstituentPriceRow>> ReadConstituentPricesAsync(
        short indexIdentifier,
        DateOnly asOfDate,
        CancellationToken cancellationToken)
    {
        await using var connection = await dataSource.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        await using var command = connection.CreateCommand();
        command.CommandText = ConstituentPricesStatement;
        command.Parameters.AddWithValue("@indexIdentifier", indexIdentifier);
        command.Parameters.AddWithValue("@asOfDate", asOfDate.ToDateTime(TimeOnly.MinValue));

        var rows = new List<ConstituentPriceRow>();
        await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
        while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
        {
            rows.Add(new ConstituentPriceRow(
                reader.GetInt32(0),
                reader.GetDecimal(1),
                reader.GetDecimal(2),
                reader.IsDBNull(3) ? null : reader.GetDecimal(3),
                reader.IsDBNull(4) ? null : reader.GetDecimal(4),
                reader.IsDBNull(5) ? null : DateOnly.FromDateTime(reader.GetDateTime(5)),
                reader.IsDBNull(6) ? null : reader.GetDecimal(6)));
        }

        return rows;
    }

    public async Task<bool> WriteHourlyValueAsync(HourlyIndexValue value, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(value);

        await using var connection = await dataSource.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        await using var transaction = await connection.BeginTransactionAsync(cancellationToken).ConfigureAwait(false);

        bool changed;
        await using (var read = connection.CreateCommand())
        {
            read.Transaction = transaction;
            read.CommandText = ReadStoredStatement;
            AddKey(read, value);
            await using var reader = await read.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
            if (!await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
            {
                throw new InvalidOperationException($"The index {value.IndexIdentifier} does not exist.");
            }

            changed = reader.IsDBNull(0)
                || reader.GetDecimal(0) != value.Value
                || reader.GetDecimal(1) != value.CoveragePercent
                || reader.GetInt16(2) != value.ConstituentCount
                || reader.IsDBNull(3)
                || reader.GetDecimal(3) != value.Value;
        }

        await using (var upsert = connection.CreateCommand())
        {
            upsert.Transaction = transaction;
            upsert.CommandText = UpsertValueStatement;
            AddKey(upsert, value);
            upsert.Parameters.AddWithValue("@value", value.Value);
            upsert.Parameters.AddWithValue("@coveragePercent", value.CoveragePercent);
            upsert.Parameters.AddWithValue("@constituentCount", value.ConstituentCount);
            await upsert.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
        }

        await using (var update = connection.CreateCommand())
        {
            update.Transaction = transaction;
            update.CommandText = UpdateCurrentValueStatement;
            update.Parameters.AddWithValue("@indexIdentifier", value.IndexIdentifier);
            update.Parameters.AddWithValue("@value", value.Value);
            update.Parameters.AddWithValue("@calculatedAtUtc", value.CalculatedAtUtc);
            await update.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
        }

        await transaction.CommitAsync(cancellationToken).ConfigureAwait(false);
        return changed;
    }

    public async Task<bool> DeleteDailyClosesBeforeAsync(short indexIdentifier, DateOnly firstCloseDate, CancellationToken cancellationToken)
    {
        await using var connection = await dataSource.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        await using var command = connection.CreateCommand();
        command.CommandText = DeleteDailyClosesStatement;
        command.Parameters.AddWithValue("@indexIdentifier", indexIdentifier);
        command.Parameters.AddWithValue("@granularity", nameof(IndexValueGranularity.Daily));
        command.Parameters.AddWithValue("@firstCloseDate", firstCloseDate.ToDateTime(TimeOnly.MinValue));
        return await command.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false) > 0;
    }

    public async Task<decimal?> ReadNewestFinalCloseAsync(short indexIdentifier, CancellationToken cancellationToken)
    {
        await using var connection = await dataSource.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        await using var command = connection.CreateCommand();
        command.CommandText = NewestFinalCloseStatement;
        command.Parameters.AddWithValue("@indexIdentifier", indexIdentifier);
        command.Parameters.AddWithValue("@granularity", nameof(IndexValueGranularity.Daily));
        return await command.ExecuteScalarAsync(cancellationToken).ConfigureAwait(false) is decimal close ? close : null;
    }

    public async Task<bool> SetPreviousCloseAsync(short indexIdentifier, decimal? previousClose, CancellationToken cancellationToken)
    {
        await using var connection = await dataSource.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        await using var command = connection.CreateCommand();
        command.CommandText = SetPreviousCloseStatement;
        command.Parameters.AddWithValue("@indexIdentifier", indexIdentifier);
        command.Parameters.AddWithValue("@previousClose", previousClose);
        return await command.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false) > 0;
    }

    private static void AddKey(MySqlCommand command, HourlyIndexValue value)
    {
        command.Parameters.AddWithValue("@indexIdentifier", value.IndexIdentifier);
        command.Parameters.AddWithValue("@granularity", nameof(IndexValueGranularity.Hourly));
        command.Parameters.AddWithValue("@periodStartUtc", value.PeriodStartUtc);
    }
}
