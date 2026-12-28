using System.Globalization;
using System.Text;
using MySqlConnector;
using VirtualEconomyIndex.Domain.SourceHistory;

namespace VirtualEconomyIndex.Worker.Jobs.HistoryBackcastJob;

/// <summary><see cref="IHistoryBackcastStore"/> with parameterised statements through the singleton <see cref="MySqlDataSource"/> (rule 4).</summary>
public sealed class HistoryBackcastStore(MySqlDataSource dataSource) : IHistoryBackcastStore
{
    /// <summary>The <c>job_state</c> row that keeps the calculation key. It is not a job, so the runner never runs or changes it.</summary>
    internal const string CalculationKeyName = "HistoryBackcastCalculation";

    private const string ReadCalculationKeyStatement = "SELECT saved_state FROM job_state WHERE job_name = @jobName AND saved_state IS NOT NULL";

    private const string WriteCalculationKeyStatement = """
        INSERT INTO job_state (job_name, saved_state, has_pending_work, consecutive_failure_count, created_at_utc, updated_at_utc)
        VALUES (@jobName, @calculationKey, 0, 0, @nowUtc, @nowUtc)
        ON DUPLICATE KEY UPDATE saved_state = @calculationKey, updated_at_utc = @nowUtc
        """;

    private const string FirstOwnClosesPrefix = """
        SELECT first_close.variant_identifier, first_close.price_date, daily.close_price
        FROM (
            SELECT variant_identifier, MIN(price_date) AS price_date
            FROM reference_price_daily
            WHERE history_basis = 'Archive' AND close_price > 0 AND variant_identifier IN (
        """;

    private const string FirstOwnClosesSuffix = """
        )
            GROUP BY variant_identifier
        ) AS first_close
        JOIN reference_price_daily AS daily ON daily.variant_identifier = first_close.variant_identifier AND daily.price_date = first_close.price_date
        """;

    /// <summary>
    /// The first own close is new (no backcast before it yet), or it has become final since the previous run: the rollup still writes
    /// a day during the day after it. Or the imported day before the own close is missing or at another level, because the own closes
    /// it was scaled to were removed. Every lookup is by primary key.
    /// </summary>
    private const string OwnCloseChanged = """
        (SELECT IF(first_row.history_basis = 'Archive' AND first_row.price_date >= @previousDay, 1, 0) FROM reference_price_daily AS first_row
            WHERE first_row.variant_identifier = variant.identifier ORDER BY first_row.price_date LIMIT 1) = 1
        OR EXISTS (
            SELECT 1 FROM reference_price_daily AS ended
            WHERE ended.variant_identifier = variant.identifier AND ended.price_date >= @previousDay AND ended.price_date < @lastOpenDay AND ended.history_basis = 'Archive'
                AND NOT EXISTS (
                    SELECT 1 FROM reference_price_daily AS earlier
                    WHERE earlier.variant_identifier = ended.variant_identifier AND earlier.price_date = DATE_SUB(ended.price_date, INTERVAL 1 DAY) AND earlier.history_basis = 'Archive'))
        OR EXISTS (
            SELECT 1 FROM reference_price_daily AS own
            WHERE own.variant_identifier = variant.identifier AND own.price_date >= @previousDay AND own.history_basis = 'Archive'
                AND NOT EXISTS (
                    SELECT 1 FROM reference_price_daily AS fitting
                    WHERE fitting.variant_identifier = own.variant_identifier AND fitting.price_date = DATE_SUB(own.price_date, INTERVAL 1 DAY)
                        AND (fitting.history_basis = 'Archive'
                            OR (fitting.close_price * @maximumLevelFactor >= own.close_price AND own.close_price * @maximumLevelFactor >= fitting.close_price))))
        """;

    private const string SourcePointsPrefix = """
        SELECT variant_identifier, source_name, price_date, price_kind, price_amount, currency_code, volume
        FROM source_price_daily
        WHERE price_date >= @fromDate AND variant_identifier IN (
        """;

    private const string ExchangeRatesStatement = """
        SELECT currency.code, rate.rate_date, rate.units_per_united_states_dollar
        FROM exchange_rates AS rate
        JOIN currencies AS currency ON currency.identifier = rate.currency_identifier
        WHERE rate.units_per_united_states_dollar > 0
        ORDER BY currency.code, rate.rate_date
        """;

    private const string UpsertPrefix = """
        INSERT INTO reference_price_daily
            (variant_identifier, price_date, open_price, high_price, low_price, close_price, marketplace_count, total_quantity, listed_value, history_basis)
        VALUES 
        """;

    /// <summary>Our own closes are never overwritten (decision DATA-10): every assignment keeps the stored value of an <c>Archive</c> row.</summary>
    private const string UpsertSuffix = """
         AS incoming
        ON DUPLICATE KEY UPDATE
            open_price = IF(reference_price_daily.history_basis = 'Backcast', incoming.open_price, reference_price_daily.open_price),
            high_price = IF(reference_price_daily.history_basis = 'Backcast', incoming.high_price, reference_price_daily.high_price),
            low_price = IF(reference_price_daily.history_basis = 'Backcast', incoming.low_price, reference_price_daily.low_price),
            close_price = IF(reference_price_daily.history_basis = 'Backcast', incoming.close_price, reference_price_daily.close_price),
            marketplace_count = IF(reference_price_daily.history_basis = 'Backcast', incoming.marketplace_count, reference_price_daily.marketplace_count),
            total_quantity = IF(reference_price_daily.history_basis = 'Backcast', incoming.total_quantity, reference_price_daily.total_quantity)
        """;

    public async Task<IReadOnlyList<int>> ReadChangedVariantsAsync(
        IReadOnlyList<string> sourceNames,
        int afterVariantIdentifier,
        int lastVariantIdentifier,
        DateTime? importedSinceUtc,
        DateOnly today,
        decimal maximumLevelFactor,
        int batchSize,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(sourceNames);

        // One primary-key lookup per variant and source: every import writes the whole series, so the newest day carries its time.
        var newestImports = Enumerable.Range(0, sourceNames.Count)
            .Select(index => string.Create(CultureInfo.InvariantCulture, $"(SELECT daily.imported_at_utc FROM source_price_daily AS daily WHERE daily.variant_identifier = variant.identifier AND daily.source_name = @source{index} ORDER BY daily.price_date DESC LIMIT 1)"))
            .ToList();
        var hasSeries = string.Join(" OR ", newestImports.Select(newest => newest + " IS NOT NULL"));
        var statement = new StringBuilder("SELECT variant.identifier FROM item_variants AS variant WHERE variant.identifier > @afterVariantIdentifier AND variant.identifier <= @lastVariantIdentifier AND (")
            .Append(hasSeries)
            .Append(')');
        if (importedSinceUtc is not null)
        {
            statement
                .Append(" AND (")
                .AppendJoin(" OR ", newestImports.Select(newest => newest + " >= @importedSinceUtc"))
                .Append(" OR ")
                .Append(OwnCloseChanged)
                .Append(')');
        }

        statement.Append(" ORDER BY variant.identifier LIMIT @batchSize");
        return await ReadAsync(
            statement.ToString(),
            command =>
            {
                command.Parameters.AddWithValue("@afterVariantIdentifier", afterVariantIdentifier);
                command.Parameters.AddWithValue("@lastVariantIdentifier", lastVariantIdentifier);
                command.Parameters.AddWithValue("@batchSize", batchSize);
                AddList(command, "source", sourceNames);
                if (importedSinceUtc is { } since)
                {
                    command.Parameters.AddWithValue("@importedSinceUtc", since);
                    command.Parameters.AddWithValue("@previousDay", since.Date.AddDays(-1));
                    command.Parameters.AddWithValue("@maximumLevelFactor", maximumLevelFactor);
                    command.Parameters.AddWithValue("@lastOpenDay", today.AddDays(-1).ToDateTime(TimeOnly.MinValue));
                }
            },
            reader => reader.GetInt32(0),
            cancellationToken).ConfigureAwait(false);
    }

    public async Task<int> ReadLastVariantAsync(CancellationToken cancellationToken) =>
        (await ReadAsync("SELECT COALESCE(MAX(identifier), 0) FROM item_variants", _ => { }, reader => reader.GetInt32(0), cancellationToken).ConfigureAwait(false))[0];

    public async Task DeleteOwnPricesBeforeAsync(IReadOnlyList<int>? variantIdentifiers, DateTime fromUtc, CancellationToken cancellationToken)
    {
        var filter = variantIdentifiers is null ? string.Empty : $" AND variant_identifier IN ({ParameterNames("variant", variantIdentifiers.Count)})";
        List<string> statements =
        [
            "DELETE FROM reference_price_daily WHERE price_date < @fromDate AND history_basis = 'Archive'" + filter,
            "UPDATE reference_price_daily SET open_price = close_price, high_price = close_price, low_price = close_price WHERE price_date = @fromDate AND history_basis = 'Archive'" + filter,
            "DELETE FROM reference_price_hourly WHERE bucket_start_utc < @fromUtc" + filter,
        ];
        if (variantIdentifiers is null)
        {
            statements.Add("DELETE FROM market_capitalisation_snapshots WHERE snapshot_at_utc < @fromUtc");
        }

        await using var connection = await dataSource.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        foreach (var statement in statements)
        {
            await using var command = connection.CreateCommand();
#pragma warning disable CA2100 // Fixed SQL and generated parameter names; every value is a parameter.
            command.CommandText = statement;
#pragma warning restore CA2100
            command.Parameters.AddWithValue("@fromUtc", fromUtc);
            command.Parameters.AddWithValue("@fromDate", fromUtc.Date);
            AddList(command, "variant", variantIdentifiers ?? []);
            await command.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
        }
    }

    public async Task<IReadOnlyDictionary<int, FirstOwnClose>> ReadFirstOwnClosesAsync(IReadOnlyList<int> variantIdentifiers, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(variantIdentifiers);
        var rows = await ReadAsync(
            FirstOwnClosesPrefix + ParameterNames("variant", variantIdentifiers.Count) + FirstOwnClosesSuffix,
            command => AddList(command, "variant", variantIdentifiers),
            reader => (Variant: reader.GetInt32(0), Close: new FirstOwnClose(DateOnly.FromDateTime(reader.GetDateTime(1)), reader.GetDecimal(2))),
            cancellationToken).ConfigureAwait(false);
        return rows.ToDictionary(row => row.Variant, row => row.Close);
    }

    public async Task<IReadOnlyList<BackcastSourcePoint>> ReadSourcePointsAsync(
        IReadOnlyList<string> sourceNames,
        IReadOnlyList<int> variantIdentifiers,
        DateOnly fromDate,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(sourceNames);
        ArgumentNullException.ThrowIfNull(variantIdentifiers);
        return await ReadAsync(
            SourcePointsPrefix + ParameterNames("variant", variantIdentifiers.Count) + ") AND source_name IN (" + ParameterNames("source", sourceNames.Count) + ")",
            command =>
            {
                command.Parameters.AddWithValue("@fromDate", fromDate.ToDateTime(TimeOnly.MinValue));
                AddList(command, "variant", variantIdentifiers);
                AddList(command, "source", sourceNames);
            },
            reader => new BackcastSourcePoint(
                reader.GetInt32(0),
                reader.GetString(1),
                DateOnly.FromDateTime(reader.GetDateTime(2)),
                Enum.Parse<SourcePriceKind>(reader.GetString(3)),
                reader.GetDecimal(4),
                reader.GetString(5),
                reader.IsDBNull(6) ? null : reader.GetInt32(6)),
            cancellationToken).ConfigureAwait(false);
    }

    public async Task<IReadOnlyDictionary<string, IReadOnlyList<(DateOnly Date, decimal UnitsPerUnitedStatesDollar)>>> ReadExchangeRatesAsync(CancellationToken cancellationToken)
    {
        var rows = await ReadAsync(
            ExchangeRatesStatement,
            _ => { },
            reader => (Code: reader.GetString(0), Date: DateOnly.FromDateTime(reader.GetDateTime(1)), Units: reader.GetDecimal(2)),
            cancellationToken).ConfigureAwait(false);
        var ratesByCode = rows
            .GroupBy(row => row.Code, StringComparer.OrdinalIgnoreCase)
            .ToDictionary(
                group => group.Key,
                IReadOnlyList<(DateOnly Date, decimal UnitsPerUnitedStatesDollar)> (group) => [.. group.Select(row => (row.Date, row.Units))],
                StringComparer.OrdinalIgnoreCase);
        ratesByCode[SourcePriceDaily.GameCurrencyCode] = [];
        return ratesByCode;
    }

    public async Task UpsertAsync(IReadOnlyList<BackcastDay> days, int batchSize, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(days);
        if (days.Count == 0)
        {
            return;
        }

        await using var connection = await dataSource.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        foreach (var batch in days.Chunk(batchSize))
        {
            await using var command = connection.CreateCommand();
            var statement = new StringBuilder(UpsertPrefix);
            for (var index = 0; index < batch.Length; index++)
            {
                statement
                    .Append(index == 0 ? string.Empty : ", ")
                    .Append(CultureInfo.InvariantCulture, $"(@v{index}, @d{index}, @p{index}, @p{index}, @p{index}, @p{index}, 1, @q{index}, 0, 'Backcast')");
                command.Parameters.AddWithValue(string.Create(CultureInfo.InvariantCulture, $"@v{index}"), batch[index].VariantIdentifier);
                command.Parameters.AddWithValue(string.Create(CultureInfo.InvariantCulture, $"@d{index}"), batch[index].PriceDate.ToDateTime(TimeOnly.MinValue));
                command.Parameters.AddWithValue(string.Create(CultureInfo.InvariantCulture, $"@p{index}"), batch[index].Price);
                command.Parameters.AddWithValue(string.Create(CultureInfo.InvariantCulture, $"@q{index}"), batch[index].TotalQuantity);
            }

#pragma warning disable CA2100 // Fixed SQL and generated parameter names; every value is a parameter.
            command.CommandText = statement.Append(UpsertSuffix).ToString();
#pragma warning restore CA2100
            await command.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
        }
    }

    public async Task DeleteEarlierBackcastAsync(IReadOnlyDictionary<int, DateOnly> firstDays, DateOnly fromDate, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(firstDays);
        if (firstDays.Count == 0)
        {
            return;
        }

        await using var connection = await dataSource.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        await using var command = connection.CreateCommand();
        command.Parameters.AddWithValue("@fromDate", fromDate.ToDateTime(TimeOnly.MinValue));
        AddList(command, "variant", [.. firstDays.Keys]);
        AddList(command, "firstDay", [.. firstDays.Values.Select(day => day.ToDateTime(TimeOnly.MinValue))]);
        var ranges = Enumerable.Range(0, firstDays.Count).Select(index => string.Create(
            CultureInfo.InvariantCulture, $"(variant_identifier = @variant{index} AND price_date >= @fromDate AND price_date < @firstDay{index})"));
#pragma warning disable CA2100 // Fixed SQL and generated parameter names; every value is a parameter.
        command.CommandText = $"DELETE FROM reference_price_daily WHERE history_basis = 'Backcast' AND ({string.Join(" OR ", ranges)})";
#pragma warning restore CA2100
        await command.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
    }

    public async Task<string?> ReadCalculationKeyAsync(CancellationToken cancellationToken) =>
        (await ReadAsync(
            ReadCalculationKeyStatement,
            command => command.Parameters.AddWithValue("@jobName", CalculationKeyName),
            reader => reader.GetString(0),
            cancellationToken).ConfigureAwait(false)).FirstOrDefault();

    public async Task WriteCalculationKeyAsync(string calculationKey, DateTime nowUtc, CancellationToken cancellationToken)
    {
        await using var connection = await dataSource.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        await using var command = connection.CreateCommand();
        command.CommandText = WriteCalculationKeyStatement;
        command.Parameters.AddWithValue("@jobName", CalculationKeyName);
        command.Parameters.AddWithValue("@calculationKey", calculationKey);
        command.Parameters.AddWithValue("@nowUtc", nowUtc);
        await command.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
    }

    private static string ParameterNames(string name, int count) =>
        string.Join(", ", Enumerable.Range(0, count).Select(index => string.Create(CultureInfo.InvariantCulture, $"@{name}{index}")));

    private static void AddList<TValue>(MySqlCommand command, string name, IReadOnlyList<TValue> values)
    {
        for (var index = 0; index < values.Count; index++)
        {
            command.Parameters.AddWithValue(string.Create(CultureInfo.InvariantCulture, $"@{name}{index}"), values[index]);
        }
    }

    private async Task<List<TRow>> ReadAsync<TRow>(
        string statement,
        Action<MySqlCommand> addParameters,
        Func<MySqlDataReader, TRow> map,
        CancellationToken cancellationToken)
    {
        await using var connection = await dataSource.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        await using var command = connection.CreateCommand();
#pragma warning disable CA2100 // Constant statements of this class and lists of parameter names; every value is a parameter.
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
