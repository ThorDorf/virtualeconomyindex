using System.Globalization;
using System.Text;
using System.Text.Json;
using MySqlConnector;

namespace VirtualEconomyIndex.Worker.Jobs.MoversJob;

/// <summary><see cref="IMoversStore"/> with parameterised statements through the singleton <see cref="MySqlDataSource"/> (rule 4).</summary>
internal sealed class MoversStore(MySqlDataSource dataSource) : IMoversStore
{
    private const string GamesStatement = "SELECT identifier, slug FROM games ORDER BY identifier";

    private const string CandidatesStatement = """
        SELECT item.game_identifier, reference_price.variant_identifier, reference_price.price,
            reference_price.change_percent_24_hours, reference_price.change_percent_7_days, reference_price.change_percent_30_days,
            (SELECT MAX(summary.highest_buy_order_price)
            FROM marketplace_listing_summaries AS summary
            WHERE summary.variant_identifier = reference_price.variant_identifier) AS highest_buy_order_price,
            IF(@minimumDailyTradedValue IS NULL, NULL, IF(@minimumTradedDays IS NULL,
                (SELECT COALESCE(SUM(summary.sales_count_last_24_hours), 0)
                FROM marketplace_listing_summaries AS summary
                WHERE summary.variant_identifier = reference_price.variant_identifier),
                (SELECT COALESCE(SUM(daily.volume), 0) / 30
                FROM source_price_daily AS daily
                WHERE daily.variant_identifier = reference_price.variant_identifier AND daily.price_date >= UTC_DATE() - INTERVAL 30 DAY))) AS units_traded_per_day,
            reference_price.lowest_price
        FROM reference_prices AS reference_price
        JOIN item_variants AS variant ON variant.identifier = reference_price.variant_identifier
        JOIN items AS item ON item.identifier = variant.item_identifier
        WHERE item.game_identifier = @gameIdentifier
            AND reference_price.price >= @minimumPrice
            AND reference_price.marketplace_count >= @minimumMarketplaces
            AND reference_price.liquidity_score >= @minimumLiquidityScore
            AND (@minimumTradedDays IS NULL OR @minimumTradedDays <= (
                SELECT COUNT(DISTINCT daily.price_date)
                FROM source_price_daily AS daily
                WHERE daily.variant_identifier = reference_price.variant_identifier AND daily.price_date >= UTC_DATE() - INTERVAL 30 DAY))
        HAVING @minimumDailyTradedValue IS NULL OR units_traded_per_day * reference_price.price >= @minimumDailyTradedValue
        """;

    // The hourly table has a row only when the price changed, so the price in force at the start of each range of hours belongs to it.
    private const string PriceRangesStatement = """
        SELECT variants.identifier,
            MIN(IF(hourly.range_name = 'recent', hourly.price, NULL)),
            MAX(IF(hourly.range_name = 'recent', hourly.price, NULL)),
            MIN(IF(hourly.range_name = 'day', hourly.price, NULL)),
            MAX(IF(hourly.range_name = 'day', hourly.price, NULL)),
            MIN(week.lowest), MAX(week.highest), MIN(month.lowest), MAX(month.highest),
            MIN(before_day_start.closes)
        FROM JSON_TABLE(@variantIdentifiers, '$[*]' COLUMNS (identifier INT PATH '$')) AS variants
        LEFT JOIN LATERAL (
            SELECT 'recent' AS range_name, price FROM reference_price_hourly
            WHERE variant_identifier = variants.identifier AND bucket_start_utc >= @recentUtc AND price IS NOT NULL
            UNION ALL
            (SELECT 'recent', price FROM reference_price_hourly
            WHERE variant_identifier = variants.identifier AND bucket_start_utc < @recentUtc AND price IS NOT NULL
            ORDER BY bucket_start_utc DESC LIMIT 1)
            UNION ALL
            SELECT 'day', price FROM reference_price_hourly
            WHERE variant_identifier = variants.identifier AND bucket_start_utc >= @dayStartUtc AND bucket_start_utc < @dayStartEndUtc AND price IS NOT NULL
            UNION ALL
            (SELECT 'day', price FROM reference_price_hourly
            WHERE variant_identifier = variants.identifier AND bucket_start_utc < @dayStartUtc AND price IS NOT NULL
            ORDER BY bucket_start_utc DESC LIMIT 1)) AS hourly ON TRUE
        LEFT JOIN LATERAL (
            SELECT MIN(daily.close_price) AS lowest, MAX(daily.close_price) AS highest FROM reference_price_daily AS daily
            WHERE daily.variant_identifier = variants.identifier
                AND daily.price_date BETWEEN @weekStart AND @weekEnd) AS week ON TRUE
        LEFT JOIN LATERAL (
            SELECT MIN(daily.close_price) AS lowest, MAX(daily.close_price) AS highest FROM reference_price_daily AS daily
            WHERE daily.variant_identifier = variants.identifier
                AND daily.price_date BETWEEN @monthStart AND @monthEnd) AS month ON TRUE
        LEFT JOIN LATERAL (
            SELECT JSON_ARRAYAGG(daily.close_price) AS closes FROM reference_price_daily AS daily
            WHERE daily.variant_identifier = variants.identifier AND daily.close_price IS NOT NULL
                AND daily.price_date >= @beforeDayStart AND daily.price_date < @dayStartDate) AS before_day_start ON TRUE
        GROUP BY variants.identifier
        """;

    private const int HoursPerDay = 24;
    private const int DaysPerWeek = 7;
    private const int DaysPerMonth = 30;

    private const string StoredStatement = """
        SELECT position, variant_identifier, price, previous_price, change_percent
        FROM movers_snapshots
        WHERE game_identifier = @gameIdentifier AND window_key = @windowKey AND direction = @direction
        ORDER BY position
        FOR UPDATE
        """;

    private const string DeleteStatement = """
        DELETE FROM movers_snapshots WHERE game_identifier = @gameIdentifier AND window_key = @windowKey AND direction = @direction
        """;

    private const string InsertPrefix = """
        INSERT INTO movers_snapshots (created_at_utc, game_identifier, window_key, direction, position, variant_identifier,
            price, previous_price, change_percent, calculated_at_utc) VALUES
        """;

    public async Task<IReadOnlyList<MoversGame>> ReadGamesAsync(CancellationToken cancellationToken)
    {
        await using var connection = await dataSource.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        await using var command = connection.CreateCommand();
        command.CommandText = GamesStatement;
        var games = new List<MoversGame>();
        await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
        while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
        {
            games.Add(new MoversGame(reader.GetInt16(0), reader.GetString(1)));
        }

        return games;
    }

    public async Task<IReadOnlyList<MoverCandidate>> ReadCandidatesAsync(short gameIdentifier, MoversRules rules, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(rules);
        await using var connection = await dataSource.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        await using var command = connection.CreateCommand();
        command.CommandText = CandidatesStatement;
        command.Parameters.AddWithValue("@gameIdentifier", gameIdentifier);
        command.Parameters.AddWithValue("@minimumPrice", rules.MinimumPrice);
        command.Parameters.AddWithValue("@minimumMarketplaces", rules.MinimumMarketplaces);
        command.Parameters.AddWithValue("@minimumLiquidityScore", rules.MinimumLiquidityScore);
        command.Parameters.AddWithValue("@minimumDailyTradedValue", rules.MinimumDailyTradedValue);
        command.Parameters.AddWithValue("@minimumTradedDays", rules.MinimumTradedDays);
        var candidates = new List<MoverCandidate>();
        await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
        while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
        {
            candidates.Add(new MoverCandidate(
                reader.GetInt16(0),
                reader.GetInt32(1),
                reader.GetDecimal(2),
                reader.IsDBNull(3) ? null : reader.GetDecimal(3),
                reader.IsDBNull(4) ? null : reader.GetDecimal(4),
                reader.IsDBNull(5) ? null : reader.GetDecimal(5),
                HighestBuyOrderPrice: reader.IsDBNull(6) ? null : reader.GetDecimal(6),
                UnitsTradedPerDay: reader.IsDBNull(7) ? null : reader.GetDecimal(7),
                LowestPrice: reader.IsDBNull(8) ? null : reader.GetDecimal(8)));
        }

        return candidates;
    }

    public async Task<IReadOnlyList<MoverPriceRanges>> ReadPriceRangesAsync(
        IReadOnlyList<int> variantIdentifiers,
        MoversSteadyPriceOptions steadyPrices,
        DateTime nowUtc,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(variantIdentifiers);
        ArgumentNullException.ThrowIfNull(steadyPrices);
        await using var connection = await dataSource.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        await using var command = connection.CreateCommand();
        command.CommandText = PriceRangesStatement;
        command.Parameters.AddWithValue("@variantIdentifiers", JsonSerializer.Serialize(variantIdentifiers));
        command.Parameters.AddWithValue("@recentUtc", nowUtc.AddHours(-steadyPrices.RecentHours));
        command.Parameters.AddWithValue("@dayStartUtc", nowUtc.AddHours(-HoursPerDay - steadyPrices.HoursAroundDayStart));
        command.Parameters.AddWithValue("@dayStartEndUtc", nowUtc.AddHours(-HoursPerDay + steadyPrices.HoursAroundDayStart));
        command.Parameters.AddWithValue("@dayStartDate", nowUtc.AddHours(-HoursPerDay).Date);
        command.Parameters.AddWithValue("@beforeDayStart", nowUtc.AddHours(-HoursPerDay).Date.AddDays(-steadyPrices.DaysBeforeDayStart));
        command.Parameters.AddWithValue("@weekStart", nowUtc.Date.AddDays(-DaysPerWeek - steadyPrices.DaysAroundOlderStarts));
        command.Parameters.AddWithValue("@weekEnd", nowUtc.Date.AddDays(-DaysPerWeek + steadyPrices.DaysAroundOlderStarts));
        command.Parameters.AddWithValue("@monthStart", nowUtc.Date.AddDays(-DaysPerMonth - steadyPrices.DaysAroundOlderStarts));
        command.Parameters.AddWithValue("@monthEnd", nowUtc.Date.AddDays(-DaysPerMonth + steadyPrices.DaysAroundOlderStarts));
        var ranges = new List<MoverPriceRanges>();
        await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
        while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
        {
            ranges.Add(new MoverPriceRanges(reader.GetInt32(0), RangeAt(1), RangeAt(3), RangeAt(5), RangeAt(7), reader.IsDBNull(9) ? null : Median(JsonSerializer.Deserialize<decimal[]>(reader.GetString(9))!)));
        }

        return ranges;

        MoverPriceRange? RangeAt(int column) =>
            reader.IsDBNull(column) ? null : new MoverPriceRange(reader.GetDecimal(column), reader.GetDecimal(column + 1));
    }

    private static decimal Median(decimal[] prices)
    {
        Array.Sort(prices);
        return (prices[(prices.Length - 1) / 2] + prices[prices.Length / 2]) / 2m;
    }

    public async Task<bool> ReplaceAsync(MoversList list, DateTime calculatedAtUtc, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(list);
        await using var connection = await dataSource.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        await using var transaction = await connection.BeginTransactionAsync(cancellationToken).ConfigureAwait(false);

        var stored = new List<MoverEntry>();
        await using (var read = connection.CreateCommand())
        {
            read.Transaction = transaction;
            read.CommandText = StoredStatement;
            AddKey(read, list);
            await using var reader = await read.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
            while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
            {
                stored.Add(new MoverEntry(reader.GetInt16(0), reader.GetInt32(1), reader.GetDecimal(2), reader.GetDecimal(3), reader.GetDecimal(4)));
            }
        }

        if (stored.SequenceEqual(list.Entries))
        {
            await transaction.CommitAsync(cancellationToken).ConfigureAwait(false);
            return false;
        }

        await using (var delete = connection.CreateCommand())
        {
            delete.Transaction = transaction;
            delete.CommandText = DeleteStatement;
            AddKey(delete, list);
            await delete.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
        }

        if (list.Entries.Count > 0)
        {
            await using var insert = BuildInsert(connection, list, calculatedAtUtc);
            insert.Transaction = transaction;
            await insert.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
        }

        await transaction.CommitAsync(cancellationToken).ConfigureAwait(false);
        return true;
    }

    /// <summary>One multi-row insert (at most <c>Movers:ListSize</c> rows, under the 1,000-row limit of TECH-3).</summary>
    internal static MySqlCommand BuildInsert(MySqlConnection connection, MoversList list, DateTime calculatedAtUtc)
    {
        var command = new MySqlCommand { Connection = connection };
        var text = new StringBuilder(InsertPrefix);
        for (var row = 0; row < list.Entries.Count; row++)
        {
            var entry = list.Entries[row];
            var suffix = row.ToString(CultureInfo.InvariantCulture);
            text.Append(row == 0 ? " (" : ", (")
                .Append("@calculatedAtUtc, @gameIdentifier, @windowKey, @direction, ")
                .Append(CultureInfo.InvariantCulture, $"@position{suffix}, @variant{suffix}, @price{suffix}, @previousPrice{suffix}, @change{suffix}, @calculatedAtUtc)");
            command.Parameters.AddWithValue("@position" + suffix, entry.Position);
            command.Parameters.AddWithValue("@variant" + suffix, entry.VariantIdentifier);
            command.Parameters.AddWithValue("@price" + suffix, entry.Price);
            command.Parameters.AddWithValue("@previousPrice" + suffix, entry.PreviousPrice);
            command.Parameters.AddWithValue("@change" + suffix, entry.ChangePercent);
        }

#pragma warning disable CA2100 // Built from a constant prefix and parameter names; every value is a parameter.
        command.CommandText = text.ToString();
#pragma warning restore CA2100
        AddKey(command, list);
        command.Parameters.AddWithValue("@calculatedAtUtc", calculatedAtUtc);
        return command;
    }

    private static void AddKey(MySqlCommand command, MoversList list)
    {
        command.Parameters.AddWithValue("@gameIdentifier", list.GameIdentifier);
        command.Parameters.AddWithValue("@windowKey", list.WindowKey);
        command.Parameters.AddWithValue("@direction", list.Direction.ToString());
    }
}
