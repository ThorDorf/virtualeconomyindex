using System.Globalization;
using System.Text;
using MySqlConnector;

namespace VirtualEconomyIndex.Worker.Jobs.DemandScoreJob;

/// <summary>
/// Raw SQL through the singleton <see cref="MySqlDataSource"/> (rule 4). Every input is one set-based statement per game; the
/// write is a multi-row update of at most <c>DemandScore:WriteBatchSize</c> rows joined to a derived table, touching only
/// <c>demand_score</c>, <c>demand_score_calculated_at_utc</c> and <c>release_priority</c>, and only on rows whose values differ.
/// </summary>
public sealed class DemandScoreStore(MySqlDataSource dataSource) : IDemandScoreStore
{
    private const string VariantsStatement = """
        SELECT variant.identifier, variant.item_identifier, item.default_variant_identifier, container.identifier, item.released_on
        FROM item_variants AS variant
        JOIN items AS item ON item.identifier = variant.item_identifier
        LEFT JOIN containers AS container ON container.item_identifier = item.identifier
        WHERE variant.game_identifier = @gameIdentifier
        """;

    private const string SalesStatement = """
        SELECT summary.variant_identifier, SUM(COALESCE(summary.sales_count_last_24_hours, 0))
        FROM marketplace_listing_summaries AS summary
        JOIN item_variants AS variant ON variant.identifier = summary.variant_identifier
        WHERE variant.game_identifier = @gameIdentifier
        GROUP BY summary.variant_identifier
        """;

    /// <summary>Sales of the window that a source reports per variant (<c>source_sales_statistics</c>).</summary>
    private const string ReportedSalesStatement = """
        SELECT statistic.variant_identifier, CAST(MAX(statistic.volume) AS DECIMAL(20, 0))
        FROM source_sales_statistics AS statistic
        JOIN item_variants AS variant ON variant.identifier = statistic.variant_identifier
        WHERE variant.game_identifier = @gameIdentifier AND statistic.window_days = DATEDIFF(@today, @windowStart)
        GROUP BY statistic.variant_identifier
        """;

    private const string ObservationProxyStatement = """
        SELECT rollup.variant_identifier, SUM(rollup.observation_count)
        FROM price_rollups_daily AS rollup
        JOIN item_variants AS variant ON variant.identifier = rollup.variant_identifier
        WHERE variant.game_identifier = @gameIdentifier AND rollup.bucket_date > @windowStart AND rollup.bucket_date <= @today
        GROUP BY rollup.variant_identifier
        """;

    private const string ListingStatement = """
        SELECT summary.variant_identifier, SUM(COALESCE(summary.quantity, 0))
        FROM marketplace_listing_summaries AS summary
        JOIN item_variants AS variant ON variant.identifier = summary.variant_identifier
        WHERE variant.game_identifier = @gameIdentifier
        GROUP BY summary.variant_identifier
        """;

    private const string MedianPriceStatement = """
        SELECT ranked.variant_identifier, AVG(ranked.close_price)
        FROM (
            SELECT daily.variant_identifier, daily.close_price,
                ROW_NUMBER() OVER (PARTITION BY daily.variant_identifier ORDER BY daily.close_price) AS row_position,
                COUNT(*) OVER (PARTITION BY daily.variant_identifier) AS row_count
            FROM reference_price_daily AS daily
            JOIN item_variants AS variant ON variant.identifier = daily.variant_identifier
            WHERE variant.game_identifier = @gameIdentifier AND daily.close_price IS NOT NULL
                AND daily.price_date > @windowStart AND daily.price_date <= @today
        ) AS ranked
        WHERE ranked.row_position IN (FLOOR((ranked.row_count + 1) / 2), CEIL((ranked.row_count + 1) / 2))
        GROUP BY ranked.variant_identifier
        """;

    public async Task<IReadOnlyList<int>> GetGameIdentifiersAsync(CancellationToken cancellationToken)
    {
        await using var connection = await dataSource.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        await using var command = connection.CreateCommand();
        command.CommandText = "SELECT identifier FROM games ORDER BY identifier";
        var identifiers = new List<int>();
        await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
        while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
        {
            identifiers.Add(reader.GetInt32(0));
        }

        return identifiers;
    }

    public async Task<DemandScoreGameInputs> ReadInputsAsync(int gameIdentifier, DateOnly today, int windowDays, CancellationToken cancellationToken)
    {
        await using var connection = await dataSource.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        var windowStart = today.AddDays(-windowDays);

        // The reported sales come first: they cover the whole game, while the daily counts exist for the few variants that a marketplace is asked about.
        var sales = await ReadSumsAsync(connection, ReportedSalesStatement, gameIdentifier, windowStart, today, cancellationToken).ConfigureAwait(false);
        if (!sales.Values.Any(value => value > 0m))
        {
            sales = await ReadSumsAsync(connection, SalesStatement, gameIdentifier, windowStart, today, cancellationToken).ConfigureAwait(false);
        }

        var usedProxy = !sales.Values.Any(value => value > 0m);
        var volume = usedProxy
            ? await ReadSumsAsync(connection, ObservationProxyStatement, gameIdentifier, windowStart, today, cancellationToken).ConfigureAwait(false)
            : sales;
        var listings = await ReadSumsAsync(connection, ListingStatement, gameIdentifier, windowStart, today, cancellationToken).ConfigureAwait(false);
        var prices = await ReadSumsAsync(connection, MedianPriceStatement, gameIdentifier, windowStart, today, cancellationToken).ConfigureAwait(false);

        var variants = new List<DemandScoreVariantInput>();
        await using var command = CreateCommand(connection, VariantsStatement, gameIdentifier, windowStart, today);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
        while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
        {
            var variantIdentifier = reader.GetInt32(0);
            variants.Add(new DemandScoreVariantInput(
                variantIdentifier,
                reader.GetInt32(1),
                reader.IsDBNull(2) ? null : reader.GetInt32(2),
                reader.IsDBNull(3) ? null : reader.GetInt32(3),
                reader.IsDBNull(4) ? null : DateOnly.FromDateTime(reader.GetDateTime(4)),
                volume.GetValueOrDefault(variantIdentifier),
                listings.GetValueOrDefault(variantIdentifier),
                prices.GetValueOrDefault(variantIdentifier)));
        }

        return new DemandScoreGameInputs(variants, usedProxy);
    }

    public async Task WriteAsync(
        int? gameIdentifier,
        DateTime calculatedAtUtc,
        IReadOnlyList<DemandScoreRow> rows,
        IReadOnlyDictionary<string, int> fixedPriorities,
        int batchSize,
        CancellationToken cancellationToken)
    {
        await using var connection = await dataSource.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        await using var transaction = await connection.BeginTransactionAsync(cancellationToken).ConfigureAwait(false);

        foreach (var (pageType, priority) in fixedPriorities)
        {
            await using var command = connection.CreateCommand();
            command.Transaction = transaction;
#pragma warning disable CA2100 // Fixed text and a fixed IS NULL or parameter choice; every value is a parameter.
            command.CommandText = $"""
                UPDATE page_index_states SET release_priority = @priority
                WHERE page_type = @pageType AND game_identifier {(gameIdentifier is null ? "IS NULL" : "= @gameIdentifier")}
                    AND release_priority <> @priority
                """;
#pragma warning restore CA2100
            command.Parameters.AddWithValue("@priority", priority);
            command.Parameters.AddWithValue("@pageType", pageType);
            if (gameIdentifier is { } game)
            {
                command.Parameters.AddWithValue("@gameIdentifier", game);
            }

            await command.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
        }

        foreach (var group in rows.GroupBy(row => row.PageType, StringComparer.Ordinal))
        {
            foreach (var batch in group.Chunk(batchSize))
            {
                await using var command = connection.CreateCommand();
                command.Transaction = transaction;
#pragma warning disable CA2100 // Built from fixed text and parameter names only; every value is a parameter.
                command.CommandText = BuildUpdate(batch.Length);
#pragma warning restore CA2100
                command.Parameters.AddWithValue("@pageType", group.Key);
                command.Parameters.AddWithValue("@calculatedAtUtc", calculatedAtUtc);
                for (var index = 0; index < batch.Length; index++)
                {
                    command.Parameters.AddWithValue(Parameter("e", index), batch[index].EntityIdentifier);
                    command.Parameters.AddWithValue(Parameter("s", index), batch[index].Score);
                    command.Parameters.AddWithValue(Parameter("r", index), batch[index].ReleasePriority);
                }

                await command.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
            }
        }

        await transaction.CommitAsync(cancellationToken).ConfigureAwait(false);
    }

    private static string Parameter(string prefix, int index) => string.Create(CultureInfo.InvariantCulture, $"@{prefix}{index}");

    private static string BuildUpdate(int rowCount)
    {
        var values = new StringBuilder();
        for (var index = 0; index < rowCount; index++)
        {
            values.Append(index == 0 ? "SELECT " : " UNION ALL SELECT ");
            values.Append(Parameter("e", index));
            if (index == 0)
            {
                values.Append(" AS entity_identifier, CAST(").Append(Parameter("s", index)).Append(" AS DECIMAL(7,6)) AS score, ")
                    .Append(Parameter("r", index)).Append(" AS priority");
            }
            else
            {
                values.Append(", CAST(").Append(Parameter("s", index)).Append(" AS DECIMAL(7,6)), ").Append(Parameter("r", index));
            }
        }

        return $"""
            UPDATE page_index_states AS page
            JOIN ({values}) AS scored ON scored.entity_identifier = page.entity_identifier
            SET page.demand_score = scored.score, page.release_priority = scored.priority,
                page.demand_score_calculated_at_utc = @calculatedAtUtc
            WHERE page.page_type = @pageType
                AND NOT (page.demand_score <=> scored.score AND page.release_priority = scored.priority
                    AND page.demand_score_calculated_at_utc <=> @calculatedAtUtc)
            """;
    }

    private static async Task<Dictionary<int, decimal>> ReadSumsAsync(
        MySqlConnection connection, string statement, int gameIdentifier, DateOnly windowStart, DateOnly today, CancellationToken cancellationToken)
    {
        var values = new Dictionary<int, decimal>();
        await using var command = CreateCommand(connection, statement, gameIdentifier, windowStart, today);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
        while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
        {
            values[reader.GetInt32(0)] = reader.IsDBNull(1) ? 0m : reader.GetDecimal(1);
        }

        return values;
    }

    private static MySqlCommand CreateCommand(MySqlConnection connection, string statement, int gameIdentifier, DateOnly windowStart, DateOnly today)
    {
        var command = connection.CreateCommand();
#pragma warning disable CA2100 // Fixed statements of this class; every value is a parameter.
        command.CommandText = statement;
#pragma warning restore CA2100
        command.Parameters.AddWithValue("@gameIdentifier", gameIdentifier);
        command.Parameters.AddWithValue("@windowStart", windowStart.ToDateTime(TimeOnly.MinValue));
        command.Parameters.AddWithValue("@today", today.ToDateTime(TimeOnly.MinValue));
        return command;
    }
}
