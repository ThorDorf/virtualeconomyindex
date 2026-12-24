using System.Globalization;
using System.Text;
using MySqlConnector;
using VirtualEconomyIndex.Domain.Catalogue;
using VirtualEconomyIndex.Worker.Jobs.ReferencePriceJob;

namespace VirtualEconomyIndex.Worker.Jobs.ReferencePriceJobChanges;

/// <summary>
/// <see cref="IReferencePriceChangeStore"/> with parameterised statements through the singleton <see cref="MySqlDataSource"/>
/// (rule 4). Statement texts hold only column names and parameter names; every value is a parameter.
/// </summary>
internal sealed class ReferencePriceChangeStore(MySqlDataSource dataSource) : IReferencePriceChangeStore
{
    /// <summary>The name of the <c>job_state</c> row that keeps the time of the last full refresh (not a job; the runner never reads it as one).</summary>
    internal const string StateName = "ReferencePriceChangeStep";

    /// <summary>The start of the names of the <c>job_state</c> rows that keep the method of each game (not jobs either).</summary>
    internal const string PriceMethodStatePrefix = "ReferencePriceMethod:";

    private const string CurrentRowsPrefix = """
        SELECT variant_identifier, price, total_quantity, marketplace_count, spread_percent
        FROM reference_prices
        WHERE variant_identifier IN 
        """;

    private const string HourlyPricesPrefix = """
        SELECT hourly.variant_identifier, hourly.price
        FROM reference_price_hourly AS hourly
        INNER JOIN (
            SELECT candidate.variant_identifier, MAX(candidate.bucket_start_utc) AS bucket_start_utc
            FROM reference_price_hourly AS candidate
            WHERE candidate.bucket_start_utc <= @atOrBeforeUtc
                AND candidate.variant_identifier IN 
        """;

    private const string HourlyPricesSuffix = """
            GROUP BY candidate.variant_identifier
        ) AS newest ON newest.variant_identifier = hourly.variant_identifier AND newest.bucket_start_utc = hourly.bucket_start_utc
        WHERE hourly.price IS NOT NULL
        """;

    private const string DailyClosesPrefix = """
        SELECT variant_identifier, close_price
        FROM reference_price_daily
        WHERE price_date = @priceDate AND close_price IS NOT NULL AND variant_identifier IN 
        """;

    private const string TradingCardClosesPrefix = """
        SELECT daily.variant_identifier, daily.close_price
        FROM item_variants AS variant
        INNER JOIN games AS game ON game.identifier = variant.game_identifier AND game.economy_type = @economyType
        INNER JOIN reference_price_daily AS daily ON daily.variant_identifier = variant.identifier
        WHERE daily.price_date > @afterDate AND daily.close_price IS NOT NULL AND variant.identifier IN 
        """;

    private const string TradingCardClosesSuffix = " ORDER BY daily.variant_identifier, daily.price_date";

    /// <summary>The eligibility of step 3 of ING-030 (PROD-2: the Steam Community Market counts whenever it is displayed).</summary>
    private const string VolumesPrefix = """
        SELECT summary.variant_identifier, SUM(summary.sales_count_last_24_hours)
        FROM marketplace_listing_summaries AS summary
        INNER JOIN marketplaces AS marketplace ON marketplace.identifier = summary.marketplace_identifier
        WHERE marketplace.includes_in_reference_price = 1
            AND marketplace.is_displayed = 1
            AND summary.lowest_price IS NOT NULL
            AND (summary.quantity IS NULL OR summary.quantity >= 1)
            AND summary.last_seen_at_utc >= @oldestSeenAtUtc
            AND summary.sales_count_last_24_hours IS NOT NULL
            AND summary.variant_identifier IN 
        """;

    private const string VolumesSuffix = " GROUP BY summary.variant_identifier";

    private const string TradedEnoughPrefix = """
        SELECT variant.identifier, reference_price.marketplace_count >= @minimumMarketplaces
            AND (SELECT COUNT(DISTINCT daily.price_date)
                FROM source_price_daily AS daily
                WHERE daily.variant_identifier = variant.identifier AND daily.price_date >= @tradedSince) >= @minimumTradedDays
        FROM item_variants AS variant
        INNER JOIN games AS game ON game.identifier = variant.game_identifier AND game.slug = @gameSlug
        INNER JOIN reference_prices AS reference_price ON reference_price.variant_identifier = variant.identifier
        WHERE variant.identifier IN 
        """;

    private const string UpdatePrefix = "UPDATE reference_prices AS target INNER JOIN (VALUES ";

    private const string UpdateSuffix = """
        ) AS incoming (variant_identifier, change_percent_24_hours, change_percent_7_days, change_percent_30_days, liquidity_score)
        ON incoming.variant_identifier = target.variant_identifier
        SET target.change_percent_24_hours = incoming.change_percent_24_hours,
            target.change_percent_7_days = incoming.change_percent_7_days,
            target.change_percent_30_days = incoming.change_percent_30_days,
            target.liquidity_score = incoming.liquidity_score
        """;

    private const string PricedVariantsStatement = """
        SELECT variant_identifier
        FROM reference_prices
        WHERE variant_identifier > @afterVariantIdentifier AND price IS NOT NULL
        ORDER BY variant_identifier
        LIMIT @batchSize
        """;

    private const string ReadRefreshStatement = "SELECT last_completed_at_utc FROM job_state WHERE job_name = @jobName";

    private const string WriteRefreshStatement = """
        INSERT INTO job_state (job_name, has_pending_work, consecutive_failure_count, last_completed_at_utc, created_at_utc, updated_at_utc)
        VALUES (@jobName, 0, 0, @refreshedAtUtc, @refreshedAtUtc, @refreshedAtUtc)
        ON DUPLICATE KEY UPDATE last_completed_at_utc = @refreshedAtUtc, updated_at_utc = @refreshedAtUtc
        """;

    /// <summary>MySQL assigns from left to right, so the time is compared with the version that was recorded before.</summary>
    private const string RecordPriceMethodStatement = """
        INSERT INTO job_state (job_name, saved_state, has_pending_work, consecutive_failure_count, created_at_utc, updated_at_utc)
        VALUES (@jobName, @version, 0, 0, @sinceUtc, @sinceUtc)
        ON DUPLICATE KEY UPDATE updated_at_utc = IF(saved_state = @version, updated_at_utc, @sinceUtc), saved_state = @version;
        SELECT updated_at_utc FROM job_state WHERE job_name = @jobName
        """;

    private const string VariantsOfGamesPrefix = """
        SELECT variant.identifier
        FROM item_variants AS variant
        INNER JOIN games AS game ON game.identifier = variant.game_identifier
        WHERE FIND_IN_SET(game.slug, @gameSlugs) > 0 AND variant.identifier IN 
        """;

    public async Task<DateTime> RecordPriceMethodAsync(string gameSlug, int version, DateTime sinceUtc, CancellationToken cancellationToken)
    {
        await using var connection = await dataSource.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        await using var command = connection.CreateCommand();
        command.CommandText = RecordPriceMethodStatement;
        command.Parameters.AddWithValue("@jobName", PriceMethodStatePrefix + gameSlug);
        command.Parameters.AddWithValue("@version", version.ToString(CultureInfo.InvariantCulture));
        command.Parameters.AddWithValue("@sinceUtc", sinceUtc);
        return DateTime.SpecifyKind((DateTime)(await command.ExecuteScalarAsync(cancellationToken).ConfigureAwait(false))!, DateTimeKind.Utc);
    }

    public async Task<IReadOnlySet<int>> ReadVariantsOfGamesAsync(
        IReadOnlyList<int> variantIdentifiers,
        IReadOnlyCollection<string> gameSlugs,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(variantIdentifiers);
        var variants = new HashSet<int>();
        if (variantIdentifiers.Count == 0 || gameSlugs.Count == 0)
        {
            return variants;
        }

        await using var connection = await dataSource.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        await using var command = connection.CreateCommand();
        command.Parameters.AddWithValue("@gameSlugs", string.Join(',', gameSlugs));
        SetListStatement(command, VariantsOfGamesPrefix, string.Empty, variantIdentifiers);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
        while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
        {
            variants.Add(reader.GetInt32(0));
        }

        return variants;
    }

    public async Task<IReadOnlyList<ReferencePriceCurrentRow>> ReadCurrentRowsAsync(
        IReadOnlyList<int> variantIdentifiers,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(variantIdentifiers);
        var rows = new List<ReferencePriceCurrentRow>(variantIdentifiers.Count);
        if (variantIdentifiers.Count == 0)
        {
            return rows;
        }

        await using var connection = await dataSource.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        await using var command = connection.CreateCommand();
        SetListStatement(command, CurrentRowsPrefix, string.Empty, variantIdentifiers);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
        while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
        {
            rows.Add(new ReferencePriceCurrentRow(
                reader.GetInt32(0),
                reader.IsDBNull(1) ? null : reader.GetDecimal(1),
                reader.GetInt32(2),
                Convert.ToInt32(reader.GetValue(3), CultureInfo.InvariantCulture),
                reader.IsDBNull(4) ? null : reader.GetDecimal(4)));
        }

        return rows;
    }

    public async Task<IReadOnlyList<ReferencePriceHistoryRow>> ReadHourlyPricesAsync(
        IReadOnlyList<int> variantIdentifiers,
        DateTime atOrBeforeUtc,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(variantIdentifiers);
        if (variantIdentifiers.Count == 0)
        {
            return [];
        }

        await using var connection = await dataSource.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        await using var command = connection.CreateCommand();
        command.Parameters.AddWithValue("@atOrBeforeUtc", atOrBeforeUtc);
        SetListStatement(command, HourlyPricesPrefix, HourlyPricesSuffix, variantIdentifiers);
        return await ReadHistoryAsync(command, cancellationToken).ConfigureAwait(false);
    }

    public async Task<IReadOnlyList<ReferencePriceHistoryRow>> ReadDailyClosesAsync(
        IReadOnlyList<int> variantIdentifiers,
        DateOnly priceDate,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(variantIdentifiers);
        if (variantIdentifiers.Count == 0)
        {
            return [];
        }

        await using var connection = await dataSource.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        await using var command = connection.CreateCommand();
        command.Parameters.AddWithValue("@priceDate", priceDate.ToDateTime(TimeOnly.MinValue));
        SetListStatement(command, DailyClosesPrefix, string.Empty, variantIdentifiers);
        return await ReadHistoryAsync(command, cancellationToken).ConfigureAwait(false);
    }

    public async Task<IReadOnlyList<ReferencePriceHistoryRow>> ReadTradingCardClosesAsync(
        IReadOnlyList<int> variantIdentifiers,
        DateOnly afterDate,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(variantIdentifiers);
        if (variantIdentifiers.Count == 0)
        {
            return [];
        }

        await using var connection = await dataSource.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        await using var command = connection.CreateCommand();
        command.Parameters.AddWithValue("@economyType", nameof(EconomyType.TradingCards));
        command.Parameters.AddWithValue("@afterDate", afterDate.ToDateTime(TimeOnly.MinValue));
        SetListStatement(command, TradingCardClosesPrefix, TradingCardClosesSuffix, variantIdentifiers);
        return await ReadHistoryAsync(command, cancellationToken).ConfigureAwait(false);
    }

    public async Task<IReadOnlyList<ReferencePriceVolumeRow>> ReadVolumesAsync(
        IReadOnlyList<int> variantIdentifiers,
        DateTime oldestSeenAtUtc,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(variantIdentifiers);
        var rows = new List<ReferencePriceVolumeRow>();
        if (variantIdentifiers.Count == 0)
        {
            return rows;
        }

        await using var connection = await dataSource.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        await using var command = connection.CreateCommand();
        command.Parameters.AddWithValue("@oldestSeenAtUtc", oldestSeenAtUtc);
        SetListStatement(command, VolumesPrefix, VolumesSuffix, variantIdentifiers);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
        while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
        {
            rows.Add(new ReferencePriceVolumeRow(reader.GetInt32(0), Convert.ToDecimal(reader.GetValue(1), CultureInfo.InvariantCulture)));
        }

        return rows;
    }

    public async Task<IReadOnlyDictionary<int, bool>> ReadTradedEnoughAsync(
        IReadOnlyList<int> variantIdentifiers,
        string gameSlug,
        ReferencePriceChangeRuleOptions rule,
        DateOnly tradedSince,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(variantIdentifiers);
        ArgumentNullException.ThrowIfNull(rule);
        var variants = new Dictionary<int, bool>();
        if (variantIdentifiers.Count == 0)
        {
            return variants;
        }

        await using var connection = await dataSource.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        await using var command = connection.CreateCommand();
        command.Parameters.AddWithValue("@gameSlug", gameSlug);
        command.Parameters.AddWithValue("@minimumMarketplaces", rule.MinimumMarketplaces);
        command.Parameters.AddWithValue("@minimumTradedDays", rule.MinimumTradedDays);
        command.Parameters.AddWithValue("@tradedSince", tradedSince.ToDateTime(TimeOnly.MinValue));
        SetListStatement(command, TradedEnoughPrefix, string.Empty, variantIdentifiers);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
        while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
        {
            variants.Add(reader.GetInt32(0), reader.GetInt32(1) != 0);
        }

        return variants;
    }

    public async Task UpdateAsync(IReadOnlyList<ReferencePriceChangeRow> rows, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(rows);
        if (rows.Count == 0)
        {
            return;
        }

        await using var connection = await dataSource.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        await using var command = BuildUpdateCommand(connection, rows);
        await command.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
    }

    public async Task<IReadOnlyList<int>> ReadPricedVariantsAsync(int afterVariantIdentifier, int batchSize, CancellationToken cancellationToken)
    {
        await using var connection = await dataSource.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        await using var command = connection.CreateCommand();
        command.CommandText = PricedVariantsStatement;
        command.Parameters.AddWithValue("@afterVariantIdentifier", afterVariantIdentifier);
        command.Parameters.AddWithValue("@batchSize", batchSize);

        var variants = new List<int>();
        await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
        while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
        {
            variants.Add(reader.GetInt32(0));
        }

        return variants;
    }

    public async Task<DateTime?> ReadLastFullRefreshAsync(CancellationToken cancellationToken)
    {
        await using var connection = await dataSource.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        await using var command = connection.CreateCommand();
        command.CommandText = ReadRefreshStatement;
        command.Parameters.AddWithValue("@jobName", StateName);
        var value = await command.ExecuteScalarAsync(cancellationToken).ConfigureAwait(false);
        return value is DateTime refreshedAt ? DateTime.SpecifyKind(refreshedAt, DateTimeKind.Utc) : null;
    }

    public async Task WriteLastFullRefreshAsync(DateTime refreshedAtUtc, CancellationToken cancellationToken)
    {
        await using var connection = await dataSource.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        await using var command = connection.CreateCommand();
        command.CommandText = WriteRefreshStatement;
        command.Parameters.AddWithValue("@jobName", StateName);
        command.Parameters.AddWithValue("@refreshedAtUtc", refreshedAtUtc);
        await command.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
    }

    /// <summary>One multi-row <c>UPDATE ... JOIN (VALUES ROW(...))</c> with one parameter per value.</summary>
    internal static MySqlCommand BuildUpdateCommand(MySqlConnection connection, IReadOnlyList<ReferencePriceChangeRow> rows)
    {
        var text = new StringBuilder(UpdatePrefix, UpdatePrefix.Length + (rows.Count * 150) + UpdateSuffix.Length);
        var command = new MySqlCommand { Connection = connection };

        for (var position = 0; position < rows.Count; position++)
        {
            var row = rows[position];
            if (position > 0)
            {
                text.Append(", ");
            }

            text.Append("ROW(");
            AppendParameter(command, text, "variant", position, row.VariantIdentifier, MySqlDbType.Int32, "SIGNED");
            text.Append(", ");
            AppendParameter(command, text, "change24Hours", position, PercentColumn.InRange(row.ChangePercent24Hours), MySqlDbType.NewDecimal, "DECIMAL(9,4)");
            text.Append(", ");
            AppendParameter(command, text, "change7Days", position, PercentColumn.InRange(row.ChangePercent7Days), MySqlDbType.NewDecimal, "DECIMAL(9,4)");
            text.Append(", ");
            AppendParameter(command, text, "change30Days", position, PercentColumn.InRange(row.ChangePercent30Days), MySqlDbType.NewDecimal, "DECIMAL(9,4)");
            text.Append(", ");
            AppendParameter(command, text, "liquidity", position, row.LiquidityScore, MySqlDbType.UByte, "UNSIGNED");
            text.Append(')');
        }

        text.Append(UpdateSuffix);

#pragma warning disable CA2100 // Only parameter names and constants are concatenated; every value is a parameter.
        command.CommandText = text.ToString();
#pragma warning restore CA2100
        return command;
    }

    private static async Task<IReadOnlyList<ReferencePriceHistoryRow>> ReadHistoryAsync(MySqlCommand command, CancellationToken cancellationToken)
    {
        var rows = new List<ReferencePriceHistoryRow>();
        await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
        while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
        {
            rows.Add(new ReferencePriceHistoryRow(reader.GetInt32(0), reader.GetDecimal(1)));
        }

        return rows;
    }

    /// <summary>Writes <c>prefix (@variant0, @variant1, ...) suffix</c> and adds the parameters.</summary>
    private static void SetListStatement(MySqlCommand command, string prefix, string suffix, IReadOnlyList<int> variantIdentifiers)
    {
        var text = new StringBuilder(prefix, prefix.Length + (variantIdentifiers.Count * 10) + suffix.Length + 4);
        text.Append('(');
        for (var position = 0; position < variantIdentifiers.Count; position++)
        {
            var name = string.Create(CultureInfo.InvariantCulture, $"@variant{position}");
            if (position > 0)
            {
                text.Append(", ");
            }

            text.Append(name);
            command.Parameters.AddWithValue(name, variantIdentifiers[position]);
        }

        text.Append(')').Append(suffix);
#pragma warning disable CA2100 // Only parameter names and constants are concatenated; every value is a parameter.
        command.CommandText = text.ToString();
#pragma warning restore CA2100
    }

    private static void AppendParameter(MySqlCommand command, StringBuilder text, string name, int position, object? value, MySqlDbType type, string castType)
    {
        var parameterName = string.Create(CultureInfo.InvariantCulture, $"@{name}{position}");
        text.Append("CAST(").Append(parameterName).Append(" AS ").Append(castType).Append(')');
        command.Parameters.Add(new MySqlParameter(parameterName, type) { Value = value ?? DBNull.Value });
    }
}
