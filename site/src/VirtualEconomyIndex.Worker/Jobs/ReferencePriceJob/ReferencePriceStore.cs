using System.Globalization;
using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Options;
using MySqlConnector;

namespace VirtualEconomyIndex.Worker.Jobs.ReferencePriceJob;

/// <summary>
/// <see cref="IReferencePriceStore"/> with parameterised statements through the singleton <see cref="MySqlDataSource"/>
/// (rule 4). The statement texts hold only column names and parameter names; every value is a parameter.
/// </summary>
internal sealed class ReferencePriceStore(MySqlDataSource dataSource, IOptions<ReferencePriceJobOptions> options) : IReferencePriceStore
{
    private const string AllVariantsStatement = """
        SELECT DISTINCT summary.variant_identifier
        FROM marketplace_listing_summaries AS summary
        WHERE summary.variant_identifier > @afterVariantIdentifier
        ORDER BY summary.variant_identifier
        LIMIT @batchSize
        """;

    private const string ChangedVariantsStatement = """
        SELECT DISTINCT summary.variant_identifier
        FROM marketplace_listing_summaries AS summary
        WHERE summary.variant_identifier > @afterVariantIdentifier
            AND (summary.last_changed_at_utc >= @changedSinceUtc OR summary.last_seen_at_utc >= @changedSinceUtc)
        ORDER BY summary.variant_identifier
        LIMIT @batchSize
        """;

    /// <summary>Step 3 of ING-030 (PROD-2: the Steam Community Market counts whenever it is displayed).</summary>
    private const string EligibleAsksStatement = """
        SELECT summary.variant_identifier, summary.marketplace_identifier, summary.lowest_price, summary.quantity,
            summary.highest_buy_order_price, summary.last_seen_at_utc, marketplace.marketplace_type = 'InGameExchange',
            FIND_IN_SET(marketplace.slug, @sharedOfferSlugs) > 0
        FROM marketplace_listing_summaries AS summary
        INNER JOIN marketplaces AS marketplace ON marketplace.identifier = summary.marketplace_identifier
        WHERE summary.variant_identifier BETWEEN @firstVariantIdentifier AND @lastVariantIdentifier
            AND marketplace.includes_in_reference_price = 1
            AND marketplace.is_displayed = 1
            AND summary.lowest_price IS NOT NULL
            AND (summary.quantity IS NULL OR summary.quantity >= 1)
            AND summary.last_seen_at_utc >= @oldestSeenAtUtc
            AND (summary.reported_at_utc IS NULL OR summary.reported_at_utc >= @oldestReportedAtUtc)
        ORDER BY summary.variant_identifier, summary.marketplace_identifier
        """;

    /// <summary>
    /// Leaves out the variants that a game's own exchange prices: there is one official price and no single false listing, so a rise
    /// to more than the outlier factor is real, and no second marketplace could ever confirm it. The games of
    /// <see cref="ReferencePriceJobOptions.GamesComparedWithDailyClose"/> are kept: their prices are single offers of players.
    /// </summary>
    private const string PreviousDailyClosesStatement = """
        SELECT daily.variant_identifier, daily.close_price
        FROM reference_price_daily AS daily
        INNER JOIN (
            SELECT candidate.variant_identifier, MAX(candidate.price_date) AS price_date
            FROM reference_price_daily AS candidate
            WHERE candidate.variant_identifier BETWEEN @firstVariantIdentifier AND @lastVariantIdentifier
                AND candidate.price_date < @beforeDate
                AND candidate.close_price > 0
                AND (NOT EXISTS (
                    SELECT 1 FROM marketplace_listing_summaries AS summary
                    INNER JOIN marketplaces AS marketplace ON marketplace.identifier = summary.marketplace_identifier
                    WHERE summary.variant_identifier = candidate.variant_identifier AND marketplace.marketplace_type = 'InGameExchange')
                  OR EXISTS (
                    SELECT 1 FROM item_variants AS variant
                    INNER JOIN games AS game ON game.identifier = variant.game_identifier
                    WHERE variant.identifier = candidate.variant_identifier AND FIND_IN_SET(game.slug, @comparedGameSlugs) > 0))
            GROUP BY candidate.variant_identifier
        ) AS newest ON newest.variant_identifier = daily.variant_identifier AND newest.price_date = daily.price_date
        """;

    /// <summary>
    /// What the items of <see cref="ReferencePriceJobOptions.GamesComparedWithDailyClose"/> were lately sold for, from the imported trades.
    /// An item is checked from its first price on, and one that really became dearer is not held back for good.
    /// </summary>
    private const string RecentTradePricesStatement = """
        SELECT trades.variant_identifier, AVG(trades.price_amount)
        FROM games AS game
        STRAIGHT_JOIN item_variants AS variant ON variant.game_identifier = game.identifier
        STRAIGHT_JOIN source_price_daily AS trades ON trades.variant_identifier = variant.identifier
        WHERE variant.identifier BETWEEN @firstVariantIdentifier AND @lastVariantIdentifier
            AND trades.price_date BETWEEN @tradesSince AND @beforeDate
            AND trades.price_amount > 0
            AND FIND_IN_SET(game.slug, @comparedGameSlugs) > 0
        GROUP BY trades.variant_identifier
        """;

    /// <summary>The <c>job_state</c> row with the version of the price rule. It is not a job, so the runner never runs or changes it.</summary>
    private const string RuleVersionName = "ReferencePriceRule";

    /// <summary>Always read first: with old statistics MySQL would otherwise read every price there is, for each batch.</summary>
    private const string CorrectedVariants = "JSON_TABLE(@corrected, '$[*]' COLUMNS (identifier INT PATH '$[0]', highest_price DECIMAL(18,4) PATH '$[1]', starts_wrong INT PATH '$[2]')) AS corrected";

    /// <summary>
    /// When the rule that made the wrong prices was replaced: the last completed first run of a rule. Later prices are the market's and stay, however much
    /// they fell since.
    /// </summary>
    private const string WrongRuleEndedAt = "COALESCE((SELECT updated_at_utc FROM job_state WHERE job_name = '" + RuleVersionName + "'), @nowUtc)";

    /// <summary>
    /// The items whose first own close is wrong. Every earlier day is an imported price that was scaled to that close, so it is wrong by as much.
    /// </summary>
    private const string StartsWrongStatement = "SELECT corrected.identifier FROM " + CorrectedVariants + """

        STRAIGHT_JOIN reference_price_daily AS daily FORCE INDEX (PRIMARY) ON daily.variant_identifier = corrected.identifier
            AND daily.price_date = (SELECT MIN(own.price_date) FROM reference_price_daily AS own
                WHERE own.variant_identifier = corrected.identifier AND own.history_basis = 'Archive')
            AND daily.close_price > corrected.highest_price AND daily.price_date <= 
        """ + WrongRuleEndedAt;

    private const string HourlyToRemove = CorrectedVariants + """

        STRAIGHT_JOIN reference_price_hourly AS hourly FORCE INDEX (PRIMARY) ON hourly.variant_identifier = corrected.identifier
            AND hourly.price > corrected.highest_price AND hourly.bucket_start_utc <= 
        """ + WrongRuleEndedAt;

    /// <summary>Our own days until the rule was replaced.</summary>
    private const string OwnDays = CorrectedVariants + """

        STRAIGHT_JOIN reference_price_daily AS daily FORCE INDEX (PRIMARY) ON daily.variant_identifier = corrected.identifier
            AND (daily.history_basis = 'Archive' AND daily.price_date <= 
        """ + WrongRuleEndedAt;

    /// <summary>The own days with a wrong close, and the days that were scaled to one: HistoryBackcastJob writes those again to the first right close.</summary>
    private const string DailyToRemove = OwnDays + """
         AND daily.close_price > corrected.highest_price OR daily.history_basis <> 'Archive' AND corrected.starts_wrong = 1)
        """;

    /// <summary>The own days with a right close that also saw a wrong price: they stay, without that price.</summary>
    private const string DailyToTrim = OwnDays + """
         AND daily.close_price <= corrected.highest_price AND (daily.high_price > corrected.highest_price OR daily.open_price > corrected.highest_price))
        """;

    private const string TrimStatement = "UPDATE " + DailyToTrim + """

        SET daily.high_price = IF(daily.high_price > corrected.highest_price,
                GREATEST(daily.close_price, IF(daily.open_price > corrected.highest_price, daily.close_price, COALESCE(daily.open_price, daily.close_price))), daily.high_price),
            daily.open_price = IF(daily.open_price > corrected.highest_price, daily.close_price, daily.open_price)
        """;

    private const string CopyHourly = """
        INSERT INTO reference_price_hourly_before_rule_2 (removed_at_utc, variant_identifier, bucket_start_utc, price, marketplace_count, total_quantity)
        SELECT @nowUtc, hourly.variant_identifier, hourly.bucket_start_utc, hourly.price, hourly.marketplace_count, hourly.total_quantity
        FROM 
        """;

    private const string CopyDaily = """
        INSERT INTO reference_price_daily_before_rule_2 (removed_at_utc, variant_identifier, price_date, open_price, high_price, low_price, close_price,
            marketplace_count, total_quantity, listed_value, history_basis)
        SELECT @nowUtc, daily.variant_identifier, daily.price_date, daily.open_price, daily.high_price, daily.low_price, daily.close_price,
            daily.marketplace_count, daily.total_quantity, daily.listed_value, daily.history_basis
        FROM 
        """;

    /// <summary>Each copy and the change it belongs to.</summary>
    private static readonly (string Copy, string Change)[] RemovalStatements =
    [
        (CopyHourly + HourlyToRemove, "DELETE hourly FROM " + HourlyToRemove),
        (CopyDaily + DailyToRemove, "DELETE daily FROM " + DailyToRemove),
        (CopyDaily + DailyToTrim, TrimStatement),
    ];

    /// <summary>The medians of the latest sales that the marketplaces report, newer than any import.</summary>
    private const string LatestSalesStatement = """
        SELECT summary.variant_identifier, game.slug, summary.median_price
        FROM marketplace_listing_summaries AS summary
        INNER JOIN marketplaces AS marketplace ON marketplace.identifier = summary.marketplace_identifier
        INNER JOIN item_variants AS variant ON variant.identifier = summary.variant_identifier
        INNER JOIN games AS game ON game.identifier = variant.game_identifier
        WHERE summary.variant_identifier BETWEEN @firstVariantIdentifier AND @lastVariantIdentifier
            AND FIND_IN_SET(game.slug, @gameSlugs) > 0
            AND marketplace.includes_in_reference_price = 1
            AND summary.median_price > 0
            AND summary.last_seen_at_utc >= @oldestSeenAtUtc
        """;

    private const string ImportedSalesStatement = """
        SELECT sale.variant_identifier, game.slug, sale.price_amount, sale.price_date
        FROM games AS game
        INNER JOIN JSON_TABLE(@saleDays, '$[*]' COLUMNS (slug VARCHAR(100) PATH '$[0]', since DATE PATH '$[1]')) AS rule ON rule.slug = game.slug
        STRAIGHT_JOIN item_variants AS variant ON variant.game_identifier = game.identifier
        STRAIGHT_JOIN source_price_daily AS sale ON sale.variant_identifier = variant.identifier
        WHERE variant.identifier BETWEEN @firstVariantIdentifier AND @lastVariantIdentifier
            AND sale.price_date >= rule.since
            AND sale.price_amount > 0
        """;

    /// <summary>The <c>job_state</c> row that says that the own prices from before the sales counted are gone.</summary>
    private const string SalesCleaningName = "ReferencePriceSalesCleaning";

    private const string OffSalesStatement = """
        SELECT corrected.identifier
        FROM JSON_TABLE(@corrected, '$[*]' COLUMNS (identifier INT PATH '$[0]', price DECIMAL(18,4) PATH '$[1]')) AS corrected
        STRAIGHT_JOIN reference_prices AS current_price ON current_price.variant_identifier = corrected.identifier
        WHERE current_price.is_from_sales = 0
            AND (current_price.price > corrected.price * (100 + @limitPercent) / 100 OR corrected.price > current_price.price * (100 + @limitPercent) / 100
                OR EXISTS (
                    SELECT 1 FROM reference_price_daily AS daily
                    WHERE daily.variant_identifier = corrected.identifier AND daily.history_basis = 'Archive'
                        AND (daily.close_price > corrected.price * (100 + @limitPercent) / 100 OR corrected.price > daily.close_price * (100 + @limitPercent) / 100))
                OR EXISTS (
                    SELECT 1 FROM reference_price_hourly AS hourly
                    WHERE hourly.variant_identifier = corrected.identifier
                        AND (hourly.price > corrected.price * (100 + @limitPercent) / 100 OR corrected.price > hourly.price * (100 + @limitPercent) / 100)))
        """;

    private const string OffersAboveSalesStatement = """
        SELECT corrected.identifier
        FROM JSON_TABLE(@corrected, '$[*]' COLUMNS (identifier INT PATH '$[0]', price DECIMAL(18,4) PATH '$[1]')) AS corrected
        WHERE EXISTS (
                SELECT 1 FROM reference_price_daily AS daily
                WHERE daily.variant_identifier = corrected.identifier AND daily.history_basis = 'Archive' AND daily.close_price > corrected.price)
            OR EXISTS (
                SELECT 1 FROM reference_price_hourly AS hourly
                WHERE hourly.variant_identifier = corrected.identifier AND hourly.price > corrected.price)
        """;

    private const string OffSalesVariants = "JSON_TABLE(@variants, '$[*]' COLUMNS (identifier INT PATH '$')) AS corrected";

    private const string OffSalesHourly = OffSalesVariants + """

        STRAIGHT_JOIN reference_price_hourly AS hourly FORCE INDEX (PRIMARY) ON hourly.variant_identifier = corrected.identifier
        """;

    private const string OffSalesDaily = OffSalesVariants + """

        STRAIGHT_JOIN reference_price_daily AS daily FORCE INDEX (PRIMARY) ON daily.variant_identifier = corrected.identifier
        """;

    private const string WriteRuleVersionStatement = """
        INSERT INTO job_state (job_name, saved_state, has_pending_work, consecutive_failure_count, created_at_utc, updated_at_utc)
        VALUES (@jobName, @version, 0, 0, @nowUtc, @nowUtc)
        ON DUPLICATE KEY UPDATE saved_state = @version, updated_at_utc = @nowUtc
        """;

    private const string UpsertPrefix = """
        INSERT INTO reference_prices (variant_identifier, price, is_from_sales, lowest_price, highest_price, lowest_marketplace_identifier,
            marketplace_count, spread_percent, total_quantity, listed_value, price_changed_at_utc, calculated_at_utc)
        VALUES 
        """;

    /// <summary>
    /// MySQL applies the assignments from left to right, so <c>price_changed_at_utc</c> is compared with the stored price before
    /// <c>price</c> is overwritten. <c>&lt;=&gt;</c> treats two nulls as equal.
    /// </summary>
    private const string UpsertSuffix = """
         AS incoming
        ON DUPLICATE KEY UPDATE
            price_changed_at_utc = IF(reference_prices.price <=> incoming.price, reference_prices.price_changed_at_utc, incoming.price_changed_at_utc),
            price = incoming.price,
            is_from_sales = incoming.is_from_sales,
            lowest_price = incoming.lowest_price,
            highest_price = incoming.highest_price,
            lowest_marketplace_identifier = incoming.lowest_marketplace_identifier,
            marketplace_count = incoming.marketplace_count,
            spread_percent = incoming.spread_percent,
            total_quantity = incoming.total_quantity,
            listed_value = incoming.listed_value,
            calculated_at_utc = incoming.calculated_at_utc
        """;

    private const string CountChangedStatement = """
        SELECT COUNT(*) FROM reference_prices WHERE price_changed_at_utc = @changedAtUtc
        """;

    private const string ChangedItemsStatement = """
        SELECT DISTINCT item.identifier, item.game_identifier
        FROM reference_prices AS current_price
        INNER JOIN item_variants AS variant ON variant.identifier = current_price.variant_identifier
        INNER JOIN items AS item ON item.identifier = variant.item_identifier
        WHERE current_price.price_changed_at_utc = @changedAtUtc
        ORDER BY item.identifier
        LIMIT @limit
        """;

    private const string ChangedGamesStatement = """
        SELECT DISTINCT item.game_identifier
        FROM reference_prices AS current_price
        INNER JOIN item_variants AS variant ON variant.identifier = current_price.variant_identifier
        INNER JOIN items AS item ON item.identifier = variant.item_identifier
        WHERE current_price.price_changed_at_utc = @changedAtUtc
        ORDER BY item.game_identifier
        """;

    public async Task<IReadOnlyList<int>> ReadVariantBatchAsync(
        int afterVariantIdentifier,
        DateTime? changedSinceUtc,
        int batchSize,
        CancellationToken cancellationToken)
    {
        await using var connection = await dataSource.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        await using var command = connection.CreateCommand();
#pragma warning disable CA2100 // One of two constant statements.
        command.CommandText = changedSinceUtc is null ? AllVariantsStatement : ChangedVariantsStatement;
#pragma warning restore CA2100
        command.Parameters.AddWithValue("@afterVariantIdentifier", afterVariantIdentifier);
        command.Parameters.AddWithValue("@batchSize", batchSize);
        if (changedSinceUtc is { } since)
        {
            command.Parameters.AddWithValue("@changedSinceUtc", since);
        }

        var variants = new List<int>();
        await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
        while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
        {
            variants.Add(reader.GetInt32(0));
        }

        return variants;
    }

    public async Task<IReadOnlyList<ReferencePriceAskRow>> ReadEligibleAsksAsync(
        int firstVariantIdentifier,
        int lastVariantIdentifier,
        DateTime oldestSeenAtUtc,
        CancellationToken cancellationToken)
    {
        await using var connection = await dataSource.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        await using var command = connection.CreateCommand();
        command.CommandText = EligibleAsksStatement;
        command.Parameters.AddWithValue("@firstVariantIdentifier", firstVariantIdentifier);
        command.Parameters.AddWithValue("@lastVariantIdentifier", lastVariantIdentifier);
        command.Parameters.AddWithValue("@oldestSeenAtUtc", oldestSeenAtUtc);
        command.Parameters.AddWithValue("@sharedOfferSlugs", string.Join(',', options.Value.MarketplacesWithSharedOffers));
        command.Parameters.AddWithValue("@oldestReportedAtUtc", oldestSeenAtUtc.AddMinutes(options.Value.MaximumAgeMinutes - options.Value.MaximumReportAgeMinutes));

        var rows = new List<ReferencePriceAskRow>();
        await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
        while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
        {
            rows.Add(new ReferencePriceAskRow(
                reader.GetInt32(0),
                reader.GetInt16(1),
                reader.GetDecimal(2),
                reader.IsDBNull(3) ? null : reader.GetInt32(3),
                reader.IsDBNull(4) ? null : reader.GetDecimal(4),
                DateTime.SpecifyKind(reader.GetDateTime(5), DateTimeKind.Utc),
                reader.GetInt32(6) == 1,
                reader.GetInt32(7) == 1));
        }

        return rows;
    }

    public async Task<IReadOnlyDictionary<int, decimal>> ReadPreviousDailyClosesAsync(
        int firstVariantIdentifier,
        int lastVariantIdentifier,
        DateOnly beforeDate,
        CancellationToken cancellationToken)
    {
        await using var connection = await dataSource.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        await using var command = connection.CreateCommand();
        command.CommandText = PreviousDailyClosesStatement;
        command.Parameters.AddWithValue("@firstVariantIdentifier", firstVariantIdentifier);
        command.Parameters.AddWithValue("@lastVariantIdentifier", lastVariantIdentifier);
        command.Parameters.AddWithValue("@beforeDate", beforeDate.ToDateTime(TimeOnly.MinValue));
        command.Parameters.AddWithValue("@tradesSince", beforeDate.AddDays(-options.Value.RecentTradeDays).ToDateTime(TimeOnly.MinValue));
        command.Parameters.AddWithValue("@comparedGameSlugs", string.Join(',', options.Value.GamesComparedWithDailyClose));

        var closes = new Dictionary<int, decimal>();
        await ReadHighestAsync(command, closes, cancellationToken).ConfigureAwait(false);
        if (options.Value.GamesComparedWithDailyClose.Count > 0)
        {
            command.CommandText = RecentTradePricesStatement;
            await ReadHighestAsync(command, closes, cancellationToken).ConfigureAwait(false);
        }

        return closes;
    }

    private static async Task ReadHighestAsync(MySqlCommand command, Dictionary<int, decimal> prices, CancellationToken cancellationToken)
    {
        await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
        while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
        {
            var variant = reader.GetInt32(0);
            prices[variant] = Math.Max(reader.GetDecimal(1), prices.GetValueOrDefault(variant));
        }
    }

    public async Task RemoveOwnPricesAsync(IReadOnlyDictionary<int, decimal> highestPrices, DateTime nowUtc, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(highestPrices);
        if (highestPrices.Count == 0)
        {
            return;
        }

        var startsWrong = new HashSet<int>();
        await using var connection = await dataSource.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        await using (var command = connection.CreateCommand())
        {
            command.CommandText = StartsWrongStatement;
            command.Parameters.AddWithValue("@corrected", Serialize());
            command.Parameters.AddWithValue("@nowUtc", nowUtc);
            await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
            while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
            {
                startsWrong.Add(reader.GetInt32(0));
            }
        }

        var variants = Serialize();
        await using var transaction = await connection.BeginTransactionAsync(cancellationToken).ConfigureAwait(false);
        foreach (var (copy, change) in RemovalStatements)
        {
            var copiedCount = await ExecuteAsync(copy).ConfigureAwait(false);
            var changedCount = await ExecuteAsync(change).ConfigureAwait(false);
            if (copiedCount != changedCount)
            {
                // The transaction is not committed, so nothing is changed.
                throw new InvalidOperationException(string.Create(
                    CultureInfo.InvariantCulture, $"Copied {copiedCount} earlier prices but would change {changedCount}: nothing was changed."));
            }
        }

        await transaction.CommitAsync(cancellationToken).ConfigureAwait(false);

        string Serialize() => JsonSerializer.Serialize(highestPrices.Select(pair => new object[]
        {
            pair.Key,
            pair.Value,
            startsWrong.Contains(pair.Key) ? 1 : 0,
        }));

        async Task<int> ExecuteAsync(string statement)
        {
            await using var command = connection.CreateCommand();
            command.Transaction = transaction;
#pragma warning disable CA2100 // One of the constant statements above.
            command.CommandText = statement;
#pragma warning restore CA2100
            command.Parameters.AddWithValue("@corrected", variants);
            command.Parameters.AddWithValue("@nowUtc", nowUtc);
            return await command.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
        }
    }

    public async Task<IReadOnlyDictionary<int, SalePrice>> ReadSalePricesAsync(
        int firstVariantIdentifier,
        int lastVariantIdentifier,
        DateTime oldestSeenAtUtc,
        DateOnly today,
        CancellationToken cancellationToken)
    {
        var rules = options.Value.SalePrices;
        if (rules.Count == 0)
        {
            return new Dictionary<int, SalePrice>();
        }

        await using var connection = await dataSource.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        await using var command = connection.CreateCommand();
        command.CommandText = ImportedSalesStatement;
        command.Parameters.AddWithValue("@firstVariantIdentifier", firstVariantIdentifier);
        command.Parameters.AddWithValue("@lastVariantIdentifier", lastVariantIdentifier);
        command.Parameters.AddWithValue("@oldestSeenAtUtc", oldestSeenAtUtc);
        command.Parameters.AddWithValue("@gameSlugs", string.Join(',', rules.Keys));
        command.Parameters.AddWithValue("@saleDays", JsonSerializer.Serialize(rules.Select(rule => new object[] { rule.Key, today.AddDays(-Math.Max(rule.Value.SaleDays, rule.Value.OldestSaleDays)) })));

        var sales = new Dictionary<int, SalePrice>();
        await ReadImportedSalesAsync(command, sales, rules, today, cancellationToken).ConfigureAwait(false);
        command.CommandText = LatestSalesStatement;
        await ReadMediansAsync(command, sales, cancellationToken).ConfigureAwait(false);
        return sales;
    }

    private static async Task ReadImportedSalesAsync(
        MySqlCommand command,
        Dictionary<int, SalePrice> sales,
        Dictionary<string, SalePriceRuleOptions> rules,
        DateOnly today,
        CancellationToken cancellationToken)
    {
        var rows = new List<(int Variant, string GameSlug, decimal Price, DateOnly Day)>();
        await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
        while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
        {
            rows.Add((reader.GetInt32(0), reader.GetString(1), reader.GetDecimal(2), DateOnly.FromDateTime(reader.GetDateTime(3))));
        }

        foreach (var variant in rows.GroupBy(row => (row.Variant, row.GameSlug)))
        {
            var prices = SalePrice.OfDays(variant.Select(row => (row.Day, row.Price)), rules[variant.Key.GameSlug], today);
            if (prices.Count > 0)
            {
                sales[variant.Key.Variant] = new SalePrice(variant.Key.GameSlug, SalePrice.Median(prices));
            }
        }
    }

    private static async Task ReadMediansAsync(MySqlCommand command, Dictionary<int, SalePrice> sales, CancellationToken cancellationToken)
    {
        var rows = new List<(int Variant, string GameSlug, decimal Price)>();
        await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
        while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
        {
            rows.Add((reader.GetInt32(0), reader.GetString(1), reader.GetDecimal(2)));
        }

        // One marketplace alone, perhaps the dearest region, does not speak louder than the imported sales.
        foreach (var variant in rows.GroupBy(row => (row.Variant, row.GameSlug)).Where(variant => variant.Skip(1).Any() || !sales.ContainsKey(variant.Key.Variant)))
        {
            sales[variant.Key.Variant] = new SalePrice(variant.Key.GameSlug, SalePrice.Median(variant.Select(row => row.Price)));
        }
    }

    public Task RemoveOwnPricesOffSalesAsync(
        IReadOnlyDictionary<int, decimal> salePrices, int limitPercent, DateTime nowUtc, CancellationToken cancellationToken) =>
        RemoveOwnPricesOfItemsAsync(OffSalesStatement, salePrices, limitPercent, nowUtc, cancellationToken);

    public Task RemoveOwnPricesOfFarOffersAsync(
        IReadOnlyDictionary<int, decimal> highestPrices, DateTime nowUtc, CancellationToken cancellationToken) =>
        RemoveOwnPricesOfItemsAsync(OffersAboveSalesStatement, highestPrices, null, nowUtc, cancellationToken);

    /// <summary>Copies and removes every own price of the variants that <paramref name="statement"/> selects from <paramref name="prices"/>.</summary>
    private async Task RemoveOwnPricesOfItemsAsync(
        string statement, IReadOnlyDictionary<int, decimal> prices, int? limitPercent, DateTime nowUtc, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(prices);
        if (prices.Count == 0)
        {
            return;
        }

        await using var connection = await dataSource.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        var variants = new List<int>();
        await using (var command = connection.CreateCommand())
        {
#pragma warning disable CA2100 // One of the constant statements above.
            command.CommandText = statement;
#pragma warning restore CA2100
            command.Parameters.AddWithValue("@corrected", JsonSerializer.Serialize(prices.Select(pair => new object[] { pair.Key, pair.Value })));
            command.Parameters.AddWithValue("@limitPercent", limitPercent);
            await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
            while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
            {
                variants.Add(reader.GetInt32(0));
            }
        }

        if (variants.Count == 0)
        {
            return;
        }

        await using var transaction = await connection.BeginTransactionAsync(cancellationToken).ConfigureAwait(false);
        await CopyAndDeleteAsync(CopyHourly + OffSalesHourly, "DELETE hourly FROM " + OffSalesHourly).ConfigureAwait(false);
        await CopyAndDeleteAsync(
            CopyDaily + OffSalesDaily + " AND daily.history_basis = 'Archive'",
            "DELETE daily FROM " + OffSalesDaily + " AND daily.history_basis = 'Archive'").ConfigureAwait(false);
        await transaction.CommitAsync(cancellationToken).ConfigureAwait(false);

        async Task CopyAndDeleteAsync(string copy, string delete)
        {
            var copiedCount = await ExecuteAsync(copy).ConfigureAwait(false);
            var deletedCount = await ExecuteAsync(delete).ConfigureAwait(false);
            if (copiedCount != deletedCount)
            {
                // The transaction is not committed, so nothing is changed.
                throw new InvalidOperationException(string.Create(
                    CultureInfo.InvariantCulture, $"Copied {copiedCount} earlier prices but would delete {deletedCount}: nothing was changed."));
            }
        }

        async Task<int> ExecuteAsync(string statement)
        {
            await using var command = connection.CreateCommand();
            command.Transaction = transaction;
#pragma warning disable CA2100 // One of the constant statements above.
            command.CommandText = statement;
#pragma warning restore CA2100
            command.Parameters.AddWithValue("@variants", JsonSerializer.Serialize(variants));
            command.Parameters.AddWithValue("@nowUtc", nowUtc);
            return await command.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
        }
    }

    public Task<int> ReadSalesCleaningVersionAsync(CancellationToken cancellationToken) => ReadVersionAsync(SalesCleaningName, cancellationToken);

    public Task WriteSalesCleaningVersionAsync(int version, DateTime nowUtc, CancellationToken cancellationToken) =>
        WriteVersionAsync(SalesCleaningName, version, nowUtc, cancellationToken);

    public Task<int> ReadRuleVersionAsync(CancellationToken cancellationToken) => ReadVersionAsync(RuleVersionName, cancellationToken);

    public Task WriteRuleVersionAsync(int version, DateTime nowUtc, CancellationToken cancellationToken) =>
        WriteVersionAsync(RuleVersionName, version, nowUtc, cancellationToken);

    private async Task<int> ReadVersionAsync(string name, CancellationToken cancellationToken)
    {
        await using var connection = await dataSource.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        await using var command = connection.CreateCommand();
        command.CommandText = "SELECT saved_state FROM job_state WHERE job_name = @jobName AND saved_state IS NOT NULL";
        command.Parameters.AddWithValue("@jobName", name);
        return await command.ExecuteScalarAsync(cancellationToken).ConfigureAwait(false) is string version
            ? int.Parse(version, CultureInfo.InvariantCulture)
            : 0;
    }

    private async Task WriteVersionAsync(string name, int version, DateTime nowUtc, CancellationToken cancellationToken)
    {
        await using var connection = await dataSource.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        await using var command = connection.CreateCommand();
        command.CommandText = WriteRuleVersionStatement;
        command.Parameters.AddWithValue("@jobName", name);
        command.Parameters.AddWithValue("@version", version.ToString(CultureInfo.InvariantCulture));
        command.Parameters.AddWithValue("@nowUtc", nowUtc);
        await command.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
    }

    public async Task UpsertAsync(IReadOnlyList<ReferencePriceRow> rows, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(rows);
        if (rows.Count == 0)
        {
            return;
        }

        await using var connection = await dataSource.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        await using var command = BuildUpsertCommand(connection, rows);
        await command.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
    }

    public async Task<int> CountChangedVariantsAsync(DateTime changedAtUtc, CancellationToken cancellationToken)
    {
        await using var connection = await dataSource.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        await using var command = connection.CreateCommand();
        command.CommandText = CountChangedStatement;
        command.Parameters.AddWithValue("@changedAtUtc", changedAtUtc);
        var count = await command.ExecuteScalarAsync(cancellationToken).ConfigureAwait(false);
        return Convert.ToInt32(count, System.Globalization.CultureInfo.InvariantCulture);
    }

    public async Task<IReadOnlyList<ReferencePriceChangedItem>> ReadChangedItemsAsync(
        DateTime changedAtUtc,
        int limit,
        CancellationToken cancellationToken)
    {
        await using var connection = await dataSource.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        await using var command = connection.CreateCommand();
        command.CommandText = ChangedItemsStatement;
        command.Parameters.AddWithValue("@changedAtUtc", changedAtUtc);
        command.Parameters.AddWithValue("@limit", limit);

        var items = new List<ReferencePriceChangedItem>();
        await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
        while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
        {
            items.Add(new ReferencePriceChangedItem(reader.GetInt32(0), reader.GetInt16(1)));
        }

        return items;
    }

    public async Task<IReadOnlyList<short>> ReadChangedGamesAsync(DateTime changedAtUtc, CancellationToken cancellationToken)
    {
        await using var connection = await dataSource.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        await using var command = connection.CreateCommand();
        command.CommandText = ChangedGamesStatement;
        command.Parameters.AddWithValue("@changedAtUtc", changedAtUtc);

        var games = new List<short>();
        await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
        while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
        {
            games.Add(reader.GetInt16(0));
        }

        return games;
    }

    /// <summary>One multi-row <c>INSERT ... ON DUPLICATE KEY UPDATE</c> with one parameter per value.</summary>
    internal static MySqlCommand BuildUpsertCommand(MySqlConnection connection, IReadOnlyList<ReferencePriceRow> rows)
    {
        var text = new StringBuilder(UpsertPrefix, UpsertPrefix.Length + (rows.Count * 160) + UpsertSuffix.Length);
        var command = new MySqlCommand { Connection = connection };

        for (var position = 0; position < rows.Count; position++)
        {
            var row = rows[position];
            if (position > 0)
            {
                text.Append(", ");
            }

            text.Append('(');
            AppendParameter(command, text, "variant", position, row.VariantIdentifier, MySqlDbType.Int32);
            text.Append(", ");
            AppendParameter(command, text, "price", position, row.Price, MySqlDbType.NewDecimal);
            text.Append(", ");
            AppendParameter(command, text, "isFromSales", position, row.IsFromSales, MySqlDbType.Bool);
            text.Append(", ");
            AppendParameter(command, text, "lowest", position, row.LowestPrice, MySqlDbType.NewDecimal);
            text.Append(", ");
            AppendParameter(command, text, "highest", position, row.HighestPrice, MySqlDbType.NewDecimal);
            text.Append(", ");
            AppendParameter(command, text, "lowestMarketplace", position, row.LowestMarketplaceIdentifier, MySqlDbType.Int16);
            text.Append(", ");
            AppendParameter(command, text, "marketplaceCount", position, row.MarketplaceCount, MySqlDbType.UByte);
            text.Append(", ");
            AppendParameter(command, text, "spread", position, row.SpreadPercent, MySqlDbType.NewDecimal);
            text.Append(", ");
            AppendParameter(command, text, "quantity", position, row.TotalQuantity, MySqlDbType.Int32);
            text.Append(", ");
            AppendParameter(command, text, "listedValue", position, row.ListedValue, MySqlDbType.NewDecimal);
            text.Append(", ");
            AppendParameter(command, text, "changedAt", position, row.CalculatedAtUtc, MySqlDbType.DateTime);
            text.Append(", ");
            AppendParameter(command, text, "calculatedAt", position, row.CalculatedAtUtc, MySqlDbType.DateTime);
            text.Append(')');
        }

        text.Append(UpsertSuffix);

#pragma warning disable CA2100 // Only parameter names and constants are concatenated; every value is a parameter.
        command.CommandText = text.ToString();
#pragma warning restore CA2100
        return command;
    }

    private static void AppendParameter(MySqlCommand command, StringBuilder text, string name, int position, object? value, MySqlDbType type)
    {
        var parameterName = string.Create(System.Globalization.CultureInfo.InvariantCulture, $"@{name}{position}");
        text.Append(parameterName);
        command.Parameters.Add(new MySqlParameter(parameterName, type) { Value = value ?? DBNull.Value });
    }
}
