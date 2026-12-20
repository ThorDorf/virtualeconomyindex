using System.Globalization;
using System.Text;
using MySqlConnector;
using VirtualEconomyIndex.Domain.Indexes;

namespace VirtualEconomyIndex.Worker.Jobs.IndexDailyCloseJob;

/// <summary>
/// <see cref="IIndexDailyCloseStore"/> with parameterised statements through the singleton <see cref="MySqlDataSource"/> (rule 4).
/// Every write that touches more than one row runs in one transaction.
/// </summary>
internal sealed class IndexDailyCloseStore(MySqlDataSource dataSource) : IIndexDailyCloseStore
{
    /// <summary>At most this many rows per multi-row insert (TECH-3).</summary>
    private const int RowsPerInsertStatement = 1000;

    private const string IndexesToCloseStatement = """
        SELECT market_index.identifier
        FROM indexes AS market_index
        WHERE market_index.status IN (@liveStatus, @draftStatus)
        ORDER BY market_index.identifier
        """;

    private const string IndexStatement = """
        SELECT market_index.identifier, market_index.slug, market_index.configuration_key, market_index.status,
            market_index.divisor, market_index.base_value, market_index.base_date
        FROM indexes AS market_index
        WHERE market_index.identifier = @indexIdentifier
        """;

    /// <summary>The close of the day, the newest hourly reference price row before the end of the day and the current reference price.</summary>
    private const string ConstituentsStatement = """
        SELECT constituent.variant_identifier, constituent.units, constituent.weight, constituent.position,
            day_close.close_price,
            last_hourly.bucket_start_utc, last_hourly.price IS NOT NULL,
            current_price.variant_identifier IS NOT NULL, current_price.price IS NOT NULL, current_price.price_changed_at_utc
        FROM index_constituents AS constituent
        LEFT JOIN reference_price_daily AS day_close ON day_close.variant_identifier = constituent.variant_identifier
            AND day_close.price_date = @day
            AND day_close.close_price > 0
        LEFT JOIN reference_prices AS current_price ON current_price.variant_identifier = constituent.variant_identifier
        LEFT JOIN LATERAL (
            SELECT hourly.bucket_start_utc, hourly.price
            FROM reference_price_hourly AS hourly
            WHERE hourly.variant_identifier = constituent.variant_identifier
                AND hourly.bucket_start_utc < @dayEndUtc
            ORDER BY hourly.bucket_start_utc DESC
            LIMIT 1
        ) AS last_hourly ON TRUE
        WHERE constituent.index_identifier = @indexIdentifier
            AND constituent.effective_to_date IS NULL
        ORDER BY constituent.position, constituent.variant_identifier
        """;

    private const string DailyCloseStatement = """
        SELECT daily_value.value, daily_value.is_final
        FROM index_values AS daily_value
        WHERE daily_value.index_identifier = @indexIdentifier
            AND daily_value.granularity = @dailyGranularity
            AND daily_value.period_start_utc = @periodStartUtc
        """;

    private const string PreviousFinalCloseStatement = """
        SELECT daily_value.value
        FROM index_values AS daily_value
        WHERE daily_value.index_identifier = @indexIdentifier
            AND daily_value.granularity = @dailyGranularity
            AND daily_value.period_start_utc < @periodStartUtc
            AND daily_value.is_final = 1
        ORDER BY daily_value.period_start_utc DESC
        LIMIT 1
        """;

    private const string HourlyValuesStatement = """
        SELECT hourly_value.value
        FROM index_values AS hourly_value
        WHERE hourly_value.index_identifier = @indexIdentifier
            AND hourly_value.granularity = @hourlyGranularity
            AND hourly_value.period_start_utc >= @periodStartUtc
            AND hourly_value.period_start_utc < @dayEndUtc
        ORDER BY hourly_value.period_start_utc
        """;

    private const string LiveMarketplacesStatement = """
        SELECT COUNT(*)
        FROM marketplaces AS marketplace
        WHERE EXISTS (
            SELECT 1
            FROM marketplace_listing_summaries AS summary
            WHERE summary.marketplace_identifier = marketplace.identifier
                AND summary.last_seen_at_utc >= @seenSinceUtc)
        """;

    private const string LockDailyCloseStatement = """
        SELECT daily_value.is_final
        FROM index_values AS daily_value
        WHERE daily_value.index_identifier = @indexIdentifier
            AND daily_value.granularity = @dailyGranularity
            AND daily_value.period_start_utc = @periodStartUtc
        FOR UPDATE
        """;

    private const string UpsertDailyCloseStatement = """
        INSERT INTO index_values (index_identifier, granularity, period_start_utc, value, open_value, high_value, low_value,
            coverage_percent, constituent_count, is_final)
        VALUES (@indexIdentifier, @dailyGranularity, @periodStartUtc, @value, @openValue, @highValue, @lowValue,
            @coveragePercent, @constituentCount, @isFinal)
        AS incoming
        ON DUPLICATE KEY UPDATE
            value = incoming.value,
            open_value = incoming.open_value,
            high_value = incoming.high_value,
            low_value = incoming.low_value,
            coverage_percent = incoming.coverage_percent,
            constituent_count = incoming.constituent_count,
            is_final = incoming.is_final
        """;

    private const string UpdatePreviousCloseStatement = """
        UPDATE indexes
        SET previous_close_value = @value
        WHERE identifier = @indexIdentifier
            AND NOT EXISTS (
                SELECT 1
                FROM index_values AS later_value
                WHERE later_value.index_identifier = @indexIdentifier
                    AND later_value.granularity = @dailyGranularity
                    AND later_value.period_start_utc > @periodStartUtc
                    AND later_value.is_final = 1)
        """;

    private const string CloseConstituentStatement = """
        UPDATE index_constituents
        SET effective_to_date = @day
        WHERE index_identifier = @indexIdentifier
            AND variant_identifier = @variantIdentifier
            AND effective_to_date IS NULL
        """;

    private const string RescaleConstituentStatement = """
        UPDATE index_constituents
        SET units = @units, weight = @weight, position = @position
        WHERE index_identifier = @indexIdentifier
            AND variant_identifier = @variantIdentifier
            AND effective_to_date IS NULL
        """;

    private const string UpdateDivisorStatement = """
        UPDATE indexes SET divisor = @divisor WHERE identifier = @indexIdentifier
        """;

    private const string UpdateDivisorAndStatusStatement = """
        UPDATE indexes SET divisor = @divisor, status = @liveStatus WHERE identifier = @indexIdentifier
        """;

    private const string ConstituentsFromStatement = """
        SELECT COUNT(*)
        FROM index_constituents AS constituent
        WHERE constituent.index_identifier = @indexIdentifier
            AND constituent.effective_from_date = @effectiveFromDate
        """;

    private const string ConstituentsEndingOnStatement = """
        SELECT COUNT(*)
        FROM index_constituents AS constituent
        WHERE constituent.index_identifier = @indexIdentifier
            AND constituent.effective_to_date = @day
        """;

    private const string LockConstituentsFromStatement = ConstituentsFromStatement + "\nFOR UPDATE";

    private const string CloseCurrentConstituentsStatement = """
        UPDATE index_constituents
        SET effective_to_date = @day
        WHERE index_identifier = @indexIdentifier
            AND effective_to_date IS NULL
        """;

    public async Task<IReadOnlyList<short>> ReadIndexIdentifiersToCloseAsync(CancellationToken cancellationToken)
    {
        await using var connection = await dataSource.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        await using var command = connection.CreateCommand();
        command.CommandText = IndexesToCloseStatement;
        command.Parameters.AddWithValue("@liveStatus", nameof(IndexStatus.Live));
        command.Parameters.AddWithValue("@draftStatus", nameof(IndexStatus.Draft));

        var identifiers = new List<short>();
        await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
        while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
        {
            identifiers.Add(reader.GetInt16(0));
        }

        return identifiers;
    }

    public async Task<CloseIndexRow?> ReadIndexAsync(short indexIdentifier, CancellationToken cancellationToken)
    {
        await using var connection = await dataSource.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        await using var command = connection.CreateCommand();
        command.CommandText = IndexStatement;
        command.Parameters.AddWithValue("@indexIdentifier", indexIdentifier);

        await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
        if (!await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
        {
            return null;
        }

        return new CloseIndexRow(
            reader.GetInt16(0),
            reader.GetString(1),
            reader.GetString(2),
            reader.GetString(3),
            reader.GetDecimal(4),
            reader.GetDecimal(5),
            DateOnly.FromDateTime(reader.GetDateTime(6)));
    }

    public async Task<IReadOnlyList<ConstituentCloseRow>> ReadCurrentConstituentsAsync(short indexIdentifier, DateOnly day, CancellationToken cancellationToken)
    {
        await using var connection = await dataSource.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        await using var command = connection.CreateCommand();
        command.CommandText = ConstituentsStatement;
        command.Parameters.AddWithValue("@indexIdentifier", indexIdentifier);
        command.Parameters.AddWithValue("@day", day.ToDateTime(TimeOnly.MinValue));
        command.Parameters.AddWithValue("@dayEndUtc", day.AddDays(1).ToDateTime(TimeOnly.MinValue));

        var rows = new List<ConstituentCloseRow>();
        await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
        while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
        {
            rows.Add(new ConstituentCloseRow(
                reader.GetInt32(0),
                reader.GetDecimal(1),
                reader.GetDecimal(2),
                reader.GetInt16(3),
                reader.IsDBNull(4) ? null : reader.GetDecimal(4),
                reader.IsDBNull(5) ? null : DateTime.SpecifyKind(reader.GetDateTime(5), DateTimeKind.Utc),
                Convert.ToInt64(reader.GetValue(6), CultureInfo.InvariantCulture) == 1,
                Convert.ToInt64(reader.GetValue(7), CultureInfo.InvariantCulture) == 1,
                Convert.ToInt64(reader.GetValue(8), CultureInfo.InvariantCulture) == 1,
                reader.IsDBNull(9) ? null : DateTime.SpecifyKind(reader.GetDateTime(9), DateTimeKind.Utc)));
        }

        return rows;
    }

    public async Task<StoredDailyClose?> ReadDailyCloseAsync(short indexIdentifier, DateOnly day, CancellationToken cancellationToken)
    {
        await using var connection = await dataSource.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        await using var command = connection.CreateCommand();
        command.CommandText = DailyCloseStatement;
        AddDailyKey(command, indexIdentifier, day);

        await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
        if (!await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
        {
            return null;
        }

        return new StoredDailyClose(reader.GetDecimal(0), reader.GetBoolean(1));
    }

    public async Task<decimal?> ReadPreviousFinalCloseAsync(short indexIdentifier, DateOnly day, CancellationToken cancellationToken)
    {
        await using var connection = await dataSource.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        await using var command = connection.CreateCommand();
        command.CommandText = PreviousFinalCloseStatement;
        AddDailyKey(command, indexIdentifier, day);

        var value = await command.ExecuteScalarAsync(cancellationToken).ConfigureAwait(false);
        return value is null or DBNull ? null : Convert.ToDecimal(value, CultureInfo.InvariantCulture);
    }

    public async Task<IReadOnlyList<decimal>> ReadHourlyValuesAsync(short indexIdentifier, DateOnly day, CancellationToken cancellationToken)
    {
        await using var connection = await dataSource.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        await using var command = connection.CreateCommand();
        command.CommandText = HourlyValuesStatement;
        command.Parameters.AddWithValue("@indexIdentifier", indexIdentifier);
        command.Parameters.AddWithValue("@hourlyGranularity", nameof(IndexValueGranularity.Hourly));
        command.Parameters.AddWithValue("@periodStartUtc", day.ToDateTime(TimeOnly.MinValue));
        command.Parameters.AddWithValue("@dayEndUtc", day.AddDays(1).ToDateTime(TimeOnly.MinValue));

        var values = new List<decimal>();
        await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
        while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
        {
            values.Add(reader.GetDecimal(0));
        }

        return values;
    }

    public async Task<int> CountLiveMarketplacesAsync(DateTime seenSinceUtc, CancellationToken cancellationToken)
    {
        await using var connection = await dataSource.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        await using var command = connection.CreateCommand();
        command.CommandText = LiveMarketplacesStatement;
        command.Parameters.AddWithValue("@seenSinceUtc", seenSinceUtc);
        return Convert.ToInt32(await command.ExecuteScalarAsync(cancellationToken).ConfigureAwait(false), CultureInfo.InvariantCulture);
    }

    public async Task<bool> WriteDailyCloseAsync(DailyCloseValue close, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(close);
        var day = DateOnly.FromDateTime(close.PeriodStartUtc);

        await using var connection = await dataSource.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        await using var transaction = await connection.BeginTransactionAsync(cancellationToken).ConfigureAwait(false);

        await using (var lockCommand = Command(connection, transaction, LockDailyCloseStatement))
        {
            AddDailyKey(lockCommand, close.IndexIdentifier, day);
            var isFinal = await lockCommand.ExecuteScalarAsync(cancellationToken).ConfigureAwait(false);
            if (isFinal is not null and not DBNull && Convert.ToBoolean(isFinal, CultureInfo.InvariantCulture))
            {
                await transaction.RollbackAsync(cancellationToken).ConfigureAwait(false);
                return false;
            }
        }

        await using (var upsert = Command(connection, transaction, UpsertDailyCloseStatement))
        {
            AddDailyKey(upsert, close.IndexIdentifier, day);
            upsert.Parameters.AddWithValue("@value", close.Value);
            upsert.Parameters.AddWithValue("@openValue", close.OpenValue);
            upsert.Parameters.AddWithValue("@highValue", close.HighValue);
            upsert.Parameters.AddWithValue("@lowValue", close.LowValue);
            upsert.Parameters.AddWithValue("@coveragePercent", close.CoveragePercent);
            upsert.Parameters.AddWithValue("@constituentCount", close.ConstituentCount);
            upsert.Parameters.AddWithValue("@isFinal", close.IsFinal);
            await upsert.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
        }

        if (close.IsFinal)
        {
            await using var update = Command(connection, transaction, UpdatePreviousCloseStatement);
            AddDailyKey(update, close.IndexIdentifier, day);
            update.Parameters.AddWithValue("@value", close.Value);
            await update.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
        }

        await transaction.CommitAsync(cancellationToken).ConfigureAwait(false);
        return true;
    }

    public async Task RemoveConstituentsAsync(
        short indexIdentifier,
        DateOnly day,
        IReadOnlyCollection<int> removedVariantIdentifiers,
        IReadOnlyList<ConstituentChange> remaining,
        decimal divisor,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(removedVariantIdentifiers);
        ArgumentNullException.ThrowIfNull(remaining);

        await using var connection = await dataSource.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        await using var transaction = await connection.BeginTransactionAsync(cancellationToken).ConfigureAwait(false);

        foreach (var variantIdentifier in removedVariantIdentifiers)
        {
            await using var close = Command(connection, transaction, CloseConstituentStatement);
            close.Parameters.AddWithValue("@indexIdentifier", indexIdentifier);
            close.Parameters.AddWithValue("@variantIdentifier", variantIdentifier);
            close.Parameters.AddWithValue("@day", day.ToDateTime(TimeOnly.MinValue));
            await close.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
        }

        foreach (var constituent in remaining)
        {
            await using var rescale = Command(connection, transaction, RescaleConstituentStatement);
            rescale.Parameters.AddWithValue("@indexIdentifier", indexIdentifier);
            rescale.Parameters.AddWithValue("@variantIdentifier", constituent.VariantIdentifier);
            rescale.Parameters.AddWithValue("@units", constituent.Units);
            rescale.Parameters.AddWithValue("@weight", constituent.Weight);
            rescale.Parameters.AddWithValue("@position", constituent.Position);
            await rescale.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
        }

        await using (var update = Command(connection, transaction, UpdateDivisorStatement))
        {
            update.Parameters.AddWithValue("@indexIdentifier", indexIdentifier);
            update.Parameters.AddWithValue("@divisor", divisor);
            await update.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
        }

        await transaction.CommitAsync(cancellationToken).ConfigureAwait(false);
    }

    public async Task<IReadOnlyDictionary<int, decimal>> ReadClosePricesAsync(IReadOnlyCollection<int> variantIdentifiers, DateOnly day, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(variantIdentifiers);
        var prices = new Dictionary<int, decimal>();
        if (variantIdentifiers.Count == 0)
        {
            return prices;
        }

        await using var connection = await dataSource.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        foreach (var chunk in variantIdentifiers.Distinct().Chunk(RowsPerInsertStatement))
        {
            await using var command = connection.CreateCommand();
            var names = new StringBuilder();
            for (var position = 0; position < chunk.Length; position++)
            {
                var name = string.Create(CultureInfo.InvariantCulture, $"@variant{position}");
                names.Append(position == 0 ? name : $", {name}");
                command.Parameters.AddWithValue(name, chunk[position]);
            }

            command.Parameters.AddWithValue("@day", day.ToDateTime(TimeOnly.MinValue));
#pragma warning disable CA2100 // Only generated parameter names are put into the statement.
            command.CommandText = $"""
                SELECT daily.variant_identifier, daily.close_price
                FROM reference_price_daily AS daily
                WHERE daily.price_date = @day
                    AND daily.close_price > 0
                    AND daily.variant_identifier IN ({names})
                """;
#pragma warning restore CA2100
            await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
            while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
            {
                prices[reader.GetInt32(0)] = reader.GetDecimal(1);
            }
        }

        return prices;
    }

    public async Task<bool> HasConstituentsEndingOnAsync(short indexIdentifier, DateOnly day, CancellationToken cancellationToken)
    {
        await using var connection = await dataSource.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        await using var command = connection.CreateCommand();
        command.CommandText = ConstituentsEndingOnStatement;
        command.Parameters.AddWithValue("@indexIdentifier", indexIdentifier);
        command.Parameters.AddWithValue("@day", day.ToDateTime(TimeOnly.MinValue));
        return Convert.ToInt64(await command.ExecuteScalarAsync(cancellationToken).ConfigureAwait(false), CultureInfo.InvariantCulture) > 0;
    }

    public async Task<bool> HasConstituentsFromAsync(short indexIdentifier, DateOnly effectiveFromDate, CancellationToken cancellationToken)
    {
        await using var connection = await dataSource.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        await using var command = connection.CreateCommand();
        command.CommandText = ConstituentsFromStatement;
        command.Parameters.AddWithValue("@indexIdentifier", indexIdentifier);
        command.Parameters.AddWithValue("@effectiveFromDate", effectiveFromDate.ToDateTime(TimeOnly.MinValue));
        return Convert.ToInt64(await command.ExecuteScalarAsync(cancellationToken).ConfigureAwait(false), CultureInfo.InvariantCulture) > 0;
    }

    public async Task<bool> ReplaceConstituentsAsync(
        short indexIdentifier,
        DateOnly day,
        IReadOnlyList<ConstituentChange> constituents,
        decimal divisor,
        bool makeLive,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(constituents);
        var effectiveFromDate = day.AddDays(1).ToDateTime(TimeOnly.MinValue);

        await using var connection = await dataSource.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        await using var transaction = await connection.BeginTransactionAsync(cancellationToken).ConfigureAwait(false);

        await using (var check = Command(connection, transaction, LockConstituentsFromStatement))
        {
            check.Parameters.AddWithValue("@indexIdentifier", indexIdentifier);
            check.Parameters.AddWithValue("@effectiveFromDate", effectiveFromDate);
            if (Convert.ToInt64(await check.ExecuteScalarAsync(cancellationToken).ConfigureAwait(false), CultureInfo.InvariantCulture) > 0)
            {
                await transaction.RollbackAsync(cancellationToken).ConfigureAwait(false);
                return false;
            }
        }

        await using (var close = Command(connection, transaction, CloseCurrentConstituentsStatement))
        {
            close.Parameters.AddWithValue("@indexIdentifier", indexIdentifier);
            close.Parameters.AddWithValue("@day", day.ToDateTime(TimeOnly.MinValue));
            await close.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
        }

        foreach (var chunk in constituents.Chunk(RowsPerInsertStatement))
        {
            await using var insert = Command(connection, transaction, string.Empty);
            var statement = new StringBuilder(
                "INSERT INTO index_constituents (index_identifier, effective_from_date, variant_identifier, effective_to_date, units, weight, position) VALUES ");
            insert.Parameters.AddWithValue("@indexIdentifier", indexIdentifier);
            insert.Parameters.AddWithValue("@effectiveFromDate", effectiveFromDate);
            for (var position = 0; position < chunk.Length; position++)
            {
                statement.Append(CultureInfo.InvariantCulture, $"{(position == 0 ? string.Empty : ", ")}(@indexIdentifier, @effectiveFromDate, @variant{position}, NULL, @units{position}, @weight{position}, @position{position})");
                insert.Parameters.AddWithValue(string.Create(CultureInfo.InvariantCulture, $"@variant{position}"), chunk[position].VariantIdentifier);
                insert.Parameters.AddWithValue(string.Create(CultureInfo.InvariantCulture, $"@units{position}"), chunk[position].Units);
                insert.Parameters.AddWithValue(string.Create(CultureInfo.InvariantCulture, $"@weight{position}"), chunk[position].Weight);
                insert.Parameters.AddWithValue(string.Create(CultureInfo.InvariantCulture, $"@position{position}"), chunk[position].Position);
            }

#pragma warning disable CA2100 // Only generated parameter names are put into the statement.
            insert.CommandText = statement.ToString();
#pragma warning restore CA2100
            await insert.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
        }

        await using (var update = Command(connection, transaction, makeLive ? UpdateDivisorAndStatusStatement : UpdateDivisorStatement))
        {
            update.Parameters.AddWithValue("@indexIdentifier", indexIdentifier);
            update.Parameters.AddWithValue("@divisor", divisor);
            if (makeLive)
            {
                update.Parameters.AddWithValue("@liveStatus", nameof(IndexStatus.Live));
            }

            await update.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
        }

        await transaction.CommitAsync(cancellationToken).ConfigureAwait(false);
        return true;
    }

    private static MySqlCommand Command(MySqlConnection connection, MySqlTransaction transaction, string statement)
    {
        var command = connection.CreateCommand();
        command.Transaction = transaction;
#pragma warning disable CA2100 // Constant statements of this class; generated statements set their text later.
        command.CommandText = statement;
#pragma warning restore CA2100
        return command;
    }

    private static void AddDailyKey(MySqlCommand command, short indexIdentifier, DateOnly day)
    {
        command.Parameters.AddWithValue("@indexIdentifier", indexIdentifier);
        command.Parameters.AddWithValue("@dailyGranularity", nameof(IndexValueGranularity.Daily));
        command.Parameters.AddWithValue("@periodStartUtc", day.ToDateTime(TimeOnly.MinValue));
    }
}
