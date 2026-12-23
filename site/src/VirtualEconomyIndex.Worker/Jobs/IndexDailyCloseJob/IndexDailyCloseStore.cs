using System.Globalization;
using System.Text;
using MySqlConnector;

namespace VirtualEconomyIndex.Worker.Jobs.IndexDailyCloseJob;

/// <summary><see cref="IIndexDailyCloseStore"/> with parameterised statements through the singleton <see cref="MySqlDataSource"/> (rule 4).</summary>
internal sealed class IndexDailyCloseStore(MySqlDataSource dataSource) : IIndexDailyCloseStore
{
    private const string IndexesStatement = """
        SELECT market_index.identifier, market_index.slug, market_index.configuration_key, market_index.status, market_index.divisor,
            market_index.base_value, market_index.base_date,
            (SELECT COUNT(*) FROM index_constituents AS constituent
                WHERE constituent.index_identifier = market_index.identifier AND constituent.effective_to_date IS NULL),
            EXISTS (SELECT 1 FROM games AS game WHERE game.identifier = market_index.game_identifier AND game.economy_type = 'InGameExchange')
        FROM indexes AS market_index
        WHERE market_index.status IN ('Live', 'Draft')
        ORDER BY market_index.identifier
        """;

    private const string ConstituentsStatement = """
        SELECT constituent.variant_identifier, constituent.effective_from_date, constituent.units, constituent.weight, constituent.position,
            latest_close.close_price, latest_close.price_date,
            previous_close.close_price AS previous_close_price, close_before_previous.close_price AS close_before_previous_price
        FROM index_constituents AS constituent
        LEFT JOIN LATERAL (
            SELECT daily.close_price, daily.price_date
            FROM reference_price_daily AS daily
            WHERE daily.variant_identifier = constituent.variant_identifier AND daily.price_date <= @day AND daily.close_price > 0
            ORDER BY daily.price_date DESC
            LIMIT 1
        ) AS latest_close ON TRUE
        LEFT JOIN LATERAL (
            SELECT daily.close_price, daily.price_date
            FROM reference_price_daily AS daily
            WHERE daily.variant_identifier = constituent.variant_identifier AND daily.price_date < latest_close.price_date AND daily.close_price > 0
            ORDER BY daily.price_date DESC
            LIMIT 1
        ) AS previous_close ON TRUE
        LEFT JOIN LATERAL (
            SELECT daily.close_price, daily.price_date
            FROM reference_price_daily AS daily
            WHERE daily.variant_identifier = constituent.variant_identifier AND daily.price_date < previous_close.price_date AND daily.close_price > 0
            ORDER BY daily.price_date DESC
            LIMIT 1
        ) AS close_before_previous ON TRUE
        WHERE constituent.index_identifier = @indexIdentifier AND constituent.effective_to_date IS NULL
        ORDER BY constituent.position, constituent.variant_identifier
        """;

    private const string HourlyStatement = """
        SELECT value FROM index_values
        WHERE index_identifier = @indexIdentifier AND granularity = 'Hourly'
            AND period_start_utc >= @dayStartUtc AND period_start_utc < @dayEndUtc
        ORDER BY period_start_utc
        """;

    private const string DailyStatement = """
        SELECT value, is_final FROM index_values
        WHERE index_identifier = @indexIdentifier AND granularity = 'Daily' AND period_start_utc = @dayStartUtc
        """;

    private const string PreviousFinalStatement = """
        SELECT value FROM index_values
        WHERE index_identifier = @indexIdentifier AND granularity = 'Daily' AND is_final = 1 AND period_start_utc < @dayStartUtc
        ORDER BY period_start_utc DESC
        LIMIT 1
        """;

    private const string ProvisionalStatement = """
        SELECT period_start_utc, value, coverage_percent FROM index_values
        WHERE index_identifier = @indexIdentifier AND granularity = 'Daily' AND is_final = 0
            AND period_start_utc >= @fromDayStartUtc AND period_start_utc < @dayStartUtc
        ORDER BY period_start_utc
        """;

    private const string ConfirmStatement = """
        UPDATE index_values SET is_final = 1
        WHERE index_identifier = @indexIdentifier AND granularity = 'Daily' AND is_final = 0
            AND period_start_utc >= @fromDayStartUtc AND period_start_utc < @dayStartUtc
        """;

    private const string LiveMarketplacesStatement = """
        SELECT COUNT(*) FROM marketplaces AS marketplace
        WHERE marketplace.is_displayed = 1 AND marketplace.marketplace_type <> 'PriceAggregator' AND (marketplace.marketplace_type = 'InGameExchange') = @isInGameExchange AND EXISTS (
            SELECT 1 FROM marketplace_listing_summaries AS summary
            WHERE summary.marketplace_identifier = marketplace.identifier AND summary.last_seen_at_utc >= @seenSinceUtc)
        """;

    private const string HasConstituentsFromStatement = """
        SELECT EXISTS (SELECT 1 FROM index_constituents WHERE index_identifier = @indexIdentifier AND effective_from_date = @effectiveFromDate)
        """;

    private const string UpsertDailyStatement = """
        INSERT INTO index_values (index_identifier, granularity, period_start_utc, value, open_value, high_value, low_value,
            coverage_percent, constituent_count, is_final)
        VALUES (@indexIdentifier, 'Daily', @dayStartUtc, @value, @openValue, @highValue, @lowValue, @coveragePercent, @constituentCount, @isFinal)
        AS incoming
        ON DUPLICATE KEY UPDATE
            value = IF(index_values.is_final = 1, index_values.value, incoming.value),
            open_value = IF(index_values.is_final = 1, index_values.open_value, incoming.open_value),
            high_value = IF(index_values.is_final = 1, index_values.high_value, incoming.high_value),
            low_value = IF(index_values.is_final = 1, index_values.low_value, incoming.low_value),
            coverage_percent = IF(index_values.is_final = 1, index_values.coverage_percent, incoming.coverage_percent),
            constituent_count = IF(index_values.is_final = 1, index_values.constituent_count, incoming.constituent_count),
            is_final = IF(index_values.is_final = 1, 1, incoming.is_final)
        """;

    private const string PreviousCloseStatement = "UPDATE indexes SET previous_close_value = @value WHERE identifier = @indexIdentifier";

    public async Task<IReadOnlyList<CloseIndexRow>> ReadIndexesAsync(CancellationToken cancellationToken) =>
        await ReadAsync(IndexesStatement, _ => { }, reader => new CloseIndexRow(
            reader.GetInt16(0),
            reader.GetString(1),
            reader.GetString(2),
            reader.GetString(3),
            reader.GetDecimal(4),
            reader.GetDecimal(5),
            DateOnly.FromDateTime(reader.GetDateTime(6)),
            Convert.ToInt32(reader.GetValue(7), CultureInfo.InvariantCulture),
            Convert.ToBoolean(reader.GetValue(8), CultureInfo.InvariantCulture)), cancellationToken).ConfigureAwait(false);

    public async Task<IReadOnlyList<ConstituentCloseRow>> ReadConstituentsAsync(short indexIdentifier, DateOnly day, CancellationToken cancellationToken) =>
        await ReadAsync(
            ConstituentsStatement,
            command =>
            {
                command.Parameters.AddWithValue("@indexIdentifier", indexIdentifier);
                command.Parameters.AddWithValue("@day", day.ToDateTime(TimeOnly.MinValue));
            },
            reader => new ConstituentCloseRow(
                reader.GetInt32(0),
                DateOnly.FromDateTime(reader.GetDateTime(1)),
                reader.GetDecimal(2),
                reader.GetDecimal(3),
                reader.GetInt16(4),
                reader.IsDBNull(5) ? null : reader.GetDecimal(5),
                reader.IsDBNull(6) ? null : DateOnly.FromDateTime(reader.GetDateTime(6)),
                reader.IsDBNull(7) ? null : reader.GetDecimal(7),
                reader.IsDBNull(8) ? null : reader.GetDecimal(8)),
            cancellationToken).ConfigureAwait(false);

    public async Task<IReadOnlyList<decimal>> ReadHourlyValuesAsync(short indexIdentifier, DateOnly day, CancellationToken cancellationToken) =>
        await ReadAsync(
            HourlyStatement,
            command =>
            {
                command.Parameters.AddWithValue("@indexIdentifier", indexIdentifier);
                command.Parameters.AddWithValue("@dayStartUtc", day.ToDateTime(TimeOnly.MinValue));
                command.Parameters.AddWithValue("@dayEndUtc", day.AddDays(1).ToDateTime(TimeOnly.MinValue));
            },
            reader => reader.GetDecimal(0),
            cancellationToken).ConfigureAwait(false);

    public async Task<StoredDailyClose?> ReadDailyCloseAsync(short indexIdentifier, DateOnly day, CancellationToken cancellationToken)
    {
        var rows = await ReadAsync(
            DailyStatement,
            command => AddDay(command, indexIdentifier, day),
            reader => new StoredDailyClose(reader.GetDecimal(0), reader.GetBoolean(1)),
            cancellationToken).ConfigureAwait(false);
        return rows.Count == 0 ? null : rows[0];
    }

    public async Task<decimal?> ReadPreviousFinalCloseAsync(short indexIdentifier, DateOnly day, CancellationToken cancellationToken)
    {
        var rows = await ReadAsync(PreviousFinalStatement, command => AddDay(command, indexIdentifier, day), reader => reader.GetDecimal(0), cancellationToken).ConfigureAwait(false);
        return rows.Count == 0 ? null : rows[0];
    }

    public async Task<IReadOnlyList<ProvisionalDailyClose>> ReadProvisionalClosesAsync(short indexIdentifier, DateOnly fromDay, DateOnly day, CancellationToken cancellationToken) =>
        await ReadAsync(
            ProvisionalStatement,
            command =>
            {
                AddDay(command, indexIdentifier, day);
                command.Parameters.AddWithValue("@fromDayStartUtc", fromDay.ToDateTime(TimeOnly.MinValue));
            },
            reader => new ProvisionalDailyClose(DateOnly.FromDateTime(reader.GetDateTime(0)), reader.GetDecimal(1), reader.GetDecimal(2)),
            cancellationToken).ConfigureAwait(false);

    public async Task ConfirmClosesAsync(short indexIdentifier, DateOnly fromDay, DateOnly day, CancellationToken cancellationToken)
    {
        await using var connection = await dataSource.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        await using var command = connection.CreateCommand();
        command.CommandText = ConfirmStatement;
        AddDay(command, indexIdentifier, day);
        command.Parameters.AddWithValue("@fromDayStartUtc", fromDay.ToDateTime(TimeOnly.MinValue));
        await command.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
    }

    public async Task<int> CountLiveMarketplacesAsync(DateTime seenSinceUtc, bool isInGameExchange, CancellationToken cancellationToken)
    {
        var rows = await ReadAsync(
            LiveMarketplacesStatement,
            command =>
            {
                command.Parameters.AddWithValue("@seenSinceUtc", seenSinceUtc);
                command.Parameters.AddWithValue("@isInGameExchange", isInGameExchange);
            },
            reader => Convert.ToInt32(reader.GetValue(0), CultureInfo.InvariantCulture),
            cancellationToken).ConfigureAwait(false);
        return rows[0];
    }

    public async Task<IReadOnlyDictionary<int, decimal>> ReadClosesAsync(IReadOnlyCollection<int> variantIdentifiers, DateOnly day, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(variantIdentifiers);
        var closes = new Dictionary<int, decimal>();
        foreach (var chunk in variantIdentifiers.Distinct().Chunk(1000))
        {
            var text = new StringBuilder("SELECT variant_identifier, close_price FROM reference_price_daily WHERE price_date = @day AND close_price > 0 AND variant_identifier IN (");
            for (var index = 0; index < chunk.Length; index++)
            {
                text.Append(index == 0 ? string.Empty : ", ").Append(CultureInfo.InvariantCulture, $"@variant{index}");
            }

            text.Append(')');
            var rows = await ReadAsync(
                text.ToString(),
                command =>
                {
                    command.Parameters.AddWithValue("@day", day.ToDateTime(TimeOnly.MinValue));
                    for (var index = 0; index < chunk.Length; index++)
                    {
                        command.Parameters.AddWithValue(string.Create(CultureInfo.InvariantCulture, $"@variant{index}"), chunk[index]);
                    }
                },
                reader => (Variant: reader.GetInt32(0), Close: reader.GetDecimal(1)),
                cancellationToken).ConfigureAwait(false);
            foreach (var (variant, close) in rows)
            {
                closes[variant] = close;
            }
        }

        return closes;
    }

    public async Task<bool> HasConstituentsFromAsync(short indexIdentifier, DateOnly effectiveFromDate, CancellationToken cancellationToken)
    {
        var rows = await ReadAsync(
            HasConstituentsFromStatement,
            command =>
            {
                command.Parameters.AddWithValue("@indexIdentifier", indexIdentifier);
                command.Parameters.AddWithValue("@effectiveFromDate", effectiveFromDate.ToDateTime(TimeOnly.MinValue));
            },
            reader => Convert.ToInt32(reader.GetValue(0), CultureInfo.InvariantCulture) != 0,
            cancellationToken).ConfigureAwait(false);
        return rows[0];
    }

    public async Task UpsertDailyCloseAsync(DailyCloseRow row, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(row);
        await using var connection = await dataSource.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        await using var transaction = await connection.BeginTransactionAsync(cancellationToken).ConfigureAwait(false);
        await using (var upsert = connection.CreateCommand())
        {
            upsert.Transaction = transaction;
            upsert.CommandText = UpsertDailyStatement;
            upsert.Parameters.AddWithValue("@indexIdentifier", row.IndexIdentifier);
            upsert.Parameters.AddWithValue("@dayStartUtc", row.PeriodStartUtc);
            upsert.Parameters.AddWithValue("@value", row.Value);
            upsert.Parameters.AddWithValue("@openValue", row.OpenValue);
            upsert.Parameters.AddWithValue("@highValue", row.HighValue);
            upsert.Parameters.AddWithValue("@lowValue", row.LowValue);
            upsert.Parameters.AddWithValue("@coveragePercent", row.CoveragePercent);
            upsert.Parameters.AddWithValue("@constituentCount", row.ConstituentCount);
            upsert.Parameters.AddWithValue("@isFinal", row.IsFinal);
            await upsert.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
        }

        if (row.IsFinal)
        {
            await using var update = connection.CreateCommand();
            update.Transaction = transaction;
            update.CommandText = PreviousCloseStatement;
            update.Parameters.AddWithValue("@indexIdentifier", row.IndexIdentifier);
            update.Parameters.AddWithValue("@value", row.Value);
            await update.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
        }

        await transaction.CommitAsync(cancellationToken).ConfigureAwait(false);
    }

    public async Task ChangeConstituentsAsync(
        short indexIdentifier,
        DateOnly day,
        IReadOnlyCollection<int> endedVariants,
        IReadOnlyList<ConstituentWrite> updated,
        IReadOnlyList<ConstituentWrite> inserted,
        decimal divisor,
        bool makeLive,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(endedVariants);
        ArgumentNullException.ThrowIfNull(updated);
        ArgumentNullException.ThrowIfNull(inserted);
        await using var connection = await dataSource.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        await using var transaction = await connection.BeginTransactionAsync(cancellationToken).ConfigureAwait(false);

        foreach (var variant in endedVariants)
        {
            await ExecuteAsync(connection, transaction, """
                UPDATE index_constituents SET effective_to_date = @day
                WHERE index_identifier = @indexIdentifier AND variant_identifier = @variant AND effective_to_date IS NULL
                """, command =>
            {
                command.Parameters.AddWithValue("@indexIdentifier", indexIdentifier);
                command.Parameters.AddWithValue("@day", day.ToDateTime(TimeOnly.MinValue));
                command.Parameters.AddWithValue("@variant", variant);
            }, cancellationToken).ConfigureAwait(false);
        }

        foreach (var row in updated)
        {
            await ExecuteAsync(connection, transaction, """
                UPDATE index_constituents SET units = @units, weight = @weight, position = @position
                WHERE index_identifier = @indexIdentifier AND variant_identifier = @variant AND effective_from_date = @effectiveFromDate
                    AND effective_to_date IS NULL
                """, command => AddConstituent(command, indexIdentifier, row), cancellationToken).ConfigureAwait(false);
        }

        foreach (var row in inserted)
        {
            await ExecuteAsync(connection, transaction, """
                INSERT INTO index_constituents (index_identifier, effective_from_date, variant_identifier, effective_to_date, units, weight, position)
                VALUES (@indexIdentifier, @effectiveFromDate, @variant, NULL, @units, @weight, @position)
                """, command => AddConstituent(command, indexIdentifier, row), cancellationToken).ConfigureAwait(false);
        }

        await ExecuteAsync(
            connection,
            transaction,
            makeLive
                ? "UPDATE indexes SET divisor = @divisor, status = 'Live', base_date = @day WHERE identifier = @indexIdentifier"
                : "UPDATE indexes SET divisor = @divisor WHERE identifier = @indexIdentifier",
            command =>
            {
                command.Parameters.AddWithValue("@indexIdentifier", indexIdentifier);
                command.Parameters.AddWithValue("@divisor", divisor);
                command.Parameters.AddWithValue("@day", day.ToDateTime(TimeOnly.MinValue));
            },
            cancellationToken).ConfigureAwait(false);

        await transaction.CommitAsync(cancellationToken).ConfigureAwait(false);
    }

    private static void AddDay(MySqlCommand command, short indexIdentifier, DateOnly day)
    {
        command.Parameters.AddWithValue("@indexIdentifier", indexIdentifier);
        command.Parameters.AddWithValue("@dayStartUtc", day.ToDateTime(TimeOnly.MinValue));
    }

    private static void AddConstituent(MySqlCommand command, short indexIdentifier, ConstituentWrite row)
    {
        command.Parameters.AddWithValue("@indexIdentifier", indexIdentifier);
        command.Parameters.AddWithValue("@effectiveFromDate", row.EffectiveFromDate.ToDateTime(TimeOnly.MinValue));
        command.Parameters.AddWithValue("@variant", row.VariantIdentifier);
        command.Parameters.AddWithValue("@units", row.Units);
        command.Parameters.AddWithValue("@weight", row.Weight);
        command.Parameters.AddWithValue("@position", row.Position);
    }

    private static async Task ExecuteAsync(
        MySqlConnection connection,
        MySqlTransaction transaction,
        string statement,
        Action<MySqlCommand> addParameters,
        CancellationToken cancellationToken)
    {
        await using var command = connection.CreateCommand();
        command.Transaction = transaction;
#pragma warning disable CA2100 // Constant statements of this class; every value is a parameter.
        command.CommandText = statement;
#pragma warning restore CA2100
        addParameters(command);
        await command.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
    }

    private async Task<List<TRow>> ReadAsync<TRow>(
        string statement,
        Action<MySqlCommand> addParameters,
        Func<MySqlDataReader, TRow> map,
        CancellationToken cancellationToken)
    {
        await using var connection = await dataSource.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        await using var command = connection.CreateCommand();
#pragma warning disable CA2100 // Constant statements of this class, or an IN list of parameter names; every value is a parameter.
        command.CommandText = statement;
#pragma warning restore CA2100
        addParameters(command);
        var rows = new List<TRow>();
        await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
        while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
        {
            rows.Add(map(reader));
        }

        return rows;
    }
}
