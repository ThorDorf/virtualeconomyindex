using System.Globalization;
using System.Text;
using Microsoft.Extensions.Options;
using MySqlConnector;
using VirtualEconomyIndex.Domain.Indexes;

namespace VirtualEconomyIndex.Worker.Jobs.MarketCapitalisationJob;

/// <summary>
/// <see cref="IMarketCapitalisationStore"/> with parameterised statements through the singleton <see cref="MySqlDataSource"/>
/// (rule 4). The statement texts hold only column names and parameter names; every value is a parameter.
/// </summary>
internal sealed class MarketCapitalisationStore(MySqlDataSource dataSource, IOptions<MarketCapitalisationJobOptions> options) : IMarketCapitalisationStore
{
    /// <summary>
    /// A game with its own currency has no market value in dollars, and its exchange publishes no listings (decision URL-3).
    /// A game without one item priced by enough marketplaces, such as a game with a single price source, would only get zeros.
    /// </summary>
    private const string GamesStatement = """
        SELECT game.identifier
        FROM games AS game
        WHERE game.native_currency_identifier IS NULL
            AND EXISTS (SELECT 1
                FROM reference_prices AS price
                JOIN item_variants AS variant ON variant.identifier = price.variant_identifier
                WHERE variant.game_identifier = game.identifier AND price.marketplace_count >= @minimumMarketplaces)
        ORDER BY game.identifier
        """;

    private const string ItemClassesStatement = """
        SELECT identifier FROM item_classes WHERE game_identifier = @gameIdentifier ORDER BY identifier
        """;

    private const string CategoriesStatement = """
        SELECT identifier, parent_category_identifier FROM item_categories WHERE game_identifier = @gameIdentifier ORDER BY identifier
        """;

    private const string VariantsStatement = """
        SELECT variant.identifier, item.item_class_identifier, item.category_identifier, variant.estimated_supply
        FROM item_variants AS variant
        INNER JOIN items AS item ON item.identifier = variant.item_identifier
        WHERE variant.game_identifier = @gameIdentifier
        ORDER BY variant.identifier
        """;

    private const string CurrentPricesStatement = """
        SELECT current_price.variant_identifier, current_price.price, current_price.marketplace_count
        FROM reference_prices AS current_price
        INNER JOIN item_variants AS variant ON variant.identifier = current_price.variant_identifier
        WHERE variant.game_identifier = @gameIdentifier AND current_price.price IS NOT NULL
        """;

    private const string VariantRangeStatement = """
        SELECT COALESCE(MIN(identifier), 0), COALESCE(MAX(identifier), -1) FROM item_variants WHERE game_identifier = @gameIdentifier
        """;

    /// <summary>The daily rollup carries the last price forward without an end, so a variant that nobody sells any more is left out here.</summary>
    private const string DailyClosesStatement = """
        SELECT daily.variant_identifier, daily.close_price, daily.marketplace_count
        FROM reference_price_daily AS daily
        INNER JOIN item_variants AS variant ON variant.identifier = daily.variant_identifier
        INNER JOIN reference_prices AS current_price ON current_price.variant_identifier = daily.variant_identifier
        WHERE variant.game_identifier = @gameIdentifier AND daily.price_date = @priceDate AND daily.close_price IS NOT NULL
            AND current_price.price IS NOT NULL AND daily.variant_identifier BETWEEN @firstVariant AND @lastVariant
        """;

    /// <summary>
    /// Our own days only: an imported day holds the number of sales in <c>total_quantity</c>, not of listings. The rows are read in
    /// the order the table is stored in; by name or by date the same pages would be read many times.
    /// </summary>
    private const string ListingTotalsStatement = """
        SELECT /*+ JOIN_ORDER(daily, variant) */ daily.variant_identifier, daily.total_quantity
        FROM reference_price_daily AS daily FORCE INDEX (PRIMARY)
        INNER JOIN item_variants AS variant ON variant.identifier = daily.variant_identifier
        WHERE variant.game_identifier = @gameIdentifier AND daily.price_date BETWEEN @fromDate AND @toDate
            AND daily.history_basis = 'Archive' AND daily.variant_identifier BETWEEN @firstVariant AND @lastVariant
        ORDER BY daily.variant_identifier, daily.price_date
        """;

    private const string DailyCloseExistsStatement = """
        SELECT COUNT(*) FROM market_capitalisation_snapshots
        WHERE scope_type = @scopeType AND scope_identifier = @gameIdentifier AND snapshot_at_utc = @snapshotAtUtc AND is_daily_close = 1
        """;

    private const string UpsertPrefix = """
        INSERT INTO market_capitalisation_snapshots (scope_type, scope_identifier, snapshot_at_utc, is_daily_close, listed_value,
            estimated_capitalisation, variant_count, priced_variant_count)
        VALUES 
        """;

    /// <summary>
    /// A row that is already a daily close keeps every value. <c>is_daily_close</c> is not assigned, so each condition reads the
    /// stored flag.
    /// </summary>
    private const string HourlyUpsertSuffix = """
         AS incoming
        ON DUPLICATE KEY UPDATE
            listed_value = IF(market_capitalisation_snapshots.is_daily_close = 1, market_capitalisation_snapshots.listed_value, incoming.listed_value),
            estimated_capitalisation = IF(market_capitalisation_snapshots.is_daily_close = 1, market_capitalisation_snapshots.estimated_capitalisation, incoming.estimated_capitalisation),
            variant_count = IF(market_capitalisation_snapshots.is_daily_close = 1, market_capitalisation_snapshots.variant_count, incoming.variant_count),
            priced_variant_count = IF(market_capitalisation_snapshots.is_daily_close = 1, market_capitalisation_snapshots.priced_variant_count, incoming.priced_variant_count)
        """;

    /// <summary>
    /// MySQL applies the assignments from left to right, so every value is decided by the stored flag before the last assignment
    /// turns an hourly row into the daily close.
    /// </summary>
    private const string DailyCloseUpsertSuffix = """
         AS incoming
        ON DUPLICATE KEY UPDATE
            listed_value = IF(market_capitalisation_snapshots.is_daily_close = 1, market_capitalisation_snapshots.listed_value, incoming.listed_value),
            estimated_capitalisation = IF(market_capitalisation_snapshots.is_daily_close = 1, market_capitalisation_snapshots.estimated_capitalisation, incoming.estimated_capitalisation),
            variant_count = IF(market_capitalisation_snapshots.is_daily_close = 1, market_capitalisation_snapshots.variant_count, incoming.variant_count),
            priced_variant_count = IF(market_capitalisation_snapshots.is_daily_close = 1, market_capitalisation_snapshots.priced_variant_count, incoming.priced_variant_count),
            is_daily_close = 1
        """;

    public async Task<IReadOnlyList<short>> ReadGameIdentifiersAsync(int minimumMarketplaces, CancellationToken cancellationToken)
    {
        await using var connection = await dataSource.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        await using var command = connection.CreateCommand();
        command.CommandText = GamesStatement;
        command.Parameters.AddWithValue("@minimumMarketplaces", minimumMarketplaces);
        var games = new List<short>();
        await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
        while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
        {
            games.Add(reader.GetInt16(0));
        }

        return games;
    }

    public async Task<CapitalisationCatalogue> ReadCatalogueAsync(short gameIdentifier, CancellationToken cancellationToken)
    {
        await using var connection = await dataSource.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);

        var itemClasses = new List<short>();
        await using (var command = CreateCommand(connection, ItemClassesStatement, gameIdentifier))
        await using (var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false))
        {
            while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
            {
                itemClasses.Add(reader.GetInt16(0));
            }
        }

        var categories = new List<CapitalisationCategoryRow>();
        await using (var command = CreateCommand(connection, CategoriesStatement, gameIdentifier))
        await using (var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false))
        {
            while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
            {
                categories.Add(new CapitalisationCategoryRow(reader.GetInt32(0), reader.IsDBNull(1) ? null : reader.GetInt32(1)));
            }
        }

        var variants = new List<CapitalisationVariantRow>();
        await using (var command = CreateCommand(connection, VariantsStatement, gameIdentifier))
        await using (var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false))
        {
            while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
            {
                variants.Add(new CapitalisationVariantRow(
                    reader.GetInt32(0),
                    reader.GetInt16(1),
                    reader.IsDBNull(2) ? null : reader.GetInt32(2),
                    reader.IsDBNull(3) ? null : reader.GetInt64(3)));
            }
        }

        return new CapitalisationCatalogue(gameIdentifier, itemClasses, categories, variants);
    }

    public async Task<IReadOnlyDictionary<int, CapitalisationPrice>> ReadCurrentPricesAsync(short gameIdentifier, CancellationToken cancellationToken)
    {
        await using var connection = await dataSource.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        await using var command = CreateCommand(connection, CurrentPricesStatement, gameIdentifier);
        var prices = new Dictionary<int, CapitalisationPrice>();
        await AddPricesAsync(prices, command, cancellationToken).ConfigureAwait(false);
        return prices;
    }

    public async Task<IReadOnlyDictionary<int, CapitalisationPrice>> ReadDailyClosesAsync(
        short gameIdentifier,
        DateOnly priceDate,
        CancellationToken cancellationToken)
    {
        await using var connection = await dataSource.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        var prices = new Dictionary<int, CapitalisationPrice>();
        foreach (var (firstVariant, lastVariant) in await ReadVariantRangesAsync(connection, gameIdentifier, cancellationToken).ConfigureAwait(false))
        {
            await using var command = CreateCommand(connection, DailyClosesStatement, gameIdentifier);
            command.Parameters.AddWithValue("@priceDate", priceDate.ToDateTime(TimeOnly.MinValue));
            command.Parameters.AddWithValue("@firstVariant", firstVariant);
            command.Parameters.AddWithValue("@lastVariant", lastVariant);
            await AddPricesAsync(prices, command, cancellationToken).ConfigureAwait(false);
        }

        return prices;
    }

    public async Task<IReadOnlyDictionary<int, IReadOnlyList<int>>> ReadDailyListingTotalsAsync(
        short gameIdentifier,
        DateOnly fromDate,
        DateOnly toDate,
        CancellationToken cancellationToken)
    {
        await using var connection = await dataSource.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        var totals = new Dictionary<int, List<int>>();
        foreach (var (firstVariant, lastVariant) in await ReadVariantRangesAsync(connection, gameIdentifier, cancellationToken).ConfigureAwait(false))
        {
            await using var command = CreateCommand(connection, ListingTotalsStatement, gameIdentifier);
            command.Parameters.AddWithValue("@fromDate", fromDate.ToDateTime(TimeOnly.MinValue));
            command.Parameters.AddWithValue("@toDate", toDate.ToDateTime(TimeOnly.MinValue));
            command.Parameters.AddWithValue("@firstVariant", firstVariant);
            command.Parameters.AddWithValue("@lastVariant", lastVariant);

            await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
            while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
            {
                var variantIdentifier = reader.GetInt32(0);
                if (!totals.TryGetValue(variantIdentifier, out var list))
                {
                    list = [];
                    totals[variantIdentifier] = list;
                }

                list.Add(reader.GetInt32(1));
            }
        }

        return totals.ToDictionary(pair => pair.Key, pair => (IReadOnlyList<int>)pair.Value);
    }

    public async Task<bool> DailyCloseExistsAsync(short gameIdentifier, DateTime snapshotAtUtc, CancellationToken cancellationToken)
    {
        await using var connection = await dataSource.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        await using var command = CreateCommand(connection, DailyCloseExistsStatement, gameIdentifier);
        command.Parameters.AddWithValue("@scopeType", nameof(CapitalisationScopeType.Game));
        command.Parameters.AddWithValue("@snapshotAtUtc", snapshotAtUtc);
        var count = await command.ExecuteScalarAsync(cancellationToken).ConfigureAwait(false);
        return Convert.ToInt32(count, CultureInfo.InvariantCulture) > 0;
    }

    public Task UpsertHourlyAsync(IReadOnlyList<MarketCapitalisationSnapshot> rows, CancellationToken cancellationToken)
    {
        return UpsertAsync(rows, HourlyUpsertSuffix, cancellationToken);
    }

    public Task UpsertDailyCloseAsync(IReadOnlyList<MarketCapitalisationSnapshot> rows, CancellationToken cancellationToken)
    {
        return UpsertAsync(rows, DailyCloseUpsertSuffix, cancellationToken);
    }

    /// <summary>One multi-row <c>INSERT ... ON DUPLICATE KEY UPDATE</c> with one parameter per value.</summary>
    internal static MySqlCommand BuildUpsertCommand(MySqlConnection connection, IReadOnlyList<MarketCapitalisationSnapshot> rows, string suffix)
    {
        var text = new StringBuilder(UpsertPrefix, UpsertPrefix.Length + (rows.Count * 120) + suffix.Length);
        var command = new MySqlCommand { Connection = connection };

        for (var position = 0; position < rows.Count; position++)
        {
            var row = rows[position];
            if (position > 0)
            {
                text.Append(", ");
            }

            text.Append('(');
            AppendParameter(command, text, "scopeType", position, row.ScopeType.ToString(), MySqlDbType.VarChar);
            text.Append(", ");
            AppendParameter(command, text, "scope", position, row.ScopeIdentifier, MySqlDbType.Int32);
            text.Append(", ");
            AppendParameter(command, text, "snapshotAt", position, row.SnapshotAtUtc, MySqlDbType.DateTime);
            text.Append(", ");
            AppendParameter(command, text, "isDailyClose", position, row.IsDailyClose, MySqlDbType.Bool);
            text.Append(", ");
            AppendParameter(command, text, "listedValue", position, row.ListedValue, MySqlDbType.NewDecimal);
            text.Append(", ");
            AppendParameter(command, text, "estimated", position, row.EstimatedCapitalisation, MySqlDbType.NewDecimal);
            text.Append(", ");
            AppendParameter(command, text, "variantCount", position, row.VariantCount, MySqlDbType.Int32);
            text.Append(", ");
            AppendParameter(command, text, "pricedVariantCount", position, row.PricedVariantCount, MySqlDbType.Int32);
            text.Append(')');
        }

        text.Append(suffix);

#pragma warning disable CA2100 // Only parameter names and constants are concatenated; every value is a parameter.
        command.CommandText = text.ToString();
#pragma warning restore CA2100
        return command;
    }

    private async Task UpsertAsync(IReadOnlyList<MarketCapitalisationSnapshot> rows, string suffix, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(rows);
        if (rows.Count == 0)
        {
            return;
        }

        await using var connection = await dataSource.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        await using var command = BuildUpsertCommand(connection, rows, suffix);
        await command.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
    }

    private async Task<IReadOnlyList<(int First, int Last)>> ReadVariantRangesAsync(
        MySqlConnection connection,
        short gameIdentifier,
        CancellationToken cancellationToken)
    {
        await using var command = CreateCommand(connection, VariantRangeStatement, gameIdentifier);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
        await reader.ReadAsync(cancellationToken).ConfigureAwait(false);
        var lastOfGame = reader.GetInt32(1);
        var ranges = new List<(int First, int Last)>();
        for (var first = reader.GetInt32(0); first <= lastOfGame; first += options.Value.VariantsPerStatement)
        {
            ranges.Add((first, Math.Min(lastOfGame, first + options.Value.VariantsPerStatement - 1)));
        }

        return ranges;
    }

    private static MySqlCommand CreateCommand(MySqlConnection connection, string statement, short gameIdentifier)
    {
        var command = connection.CreateCommand();
#pragma warning disable CA2100 // Constant statements with parameters only.
        command.CommandText = statement;
#pragma warning restore CA2100
        command.Parameters.AddWithValue("@gameIdentifier", gameIdentifier);
        return command;
    }

    private static async Task AddPricesAsync(Dictionary<int, CapitalisationPrice> prices, MySqlCommand command, CancellationToken cancellationToken)
    {
        await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
        while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
        {
            prices[reader.GetInt32(0)] = new CapitalisationPrice(
                reader.GetDecimal(1),
                Convert.ToInt32(reader.GetValue(2), CultureInfo.InvariantCulture));
        }
    }

    private static void AppendParameter(MySqlCommand command, StringBuilder text, string name, int position, object? value, MySqlDbType type)
    {
        var parameterName = string.Create(CultureInfo.InvariantCulture, $"@{name}{position}");
        text.Append(parameterName);
        command.Parameters.Add(new MySqlParameter(parameterName, type) { Value = value ?? DBNull.Value });
    }
}
