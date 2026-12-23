using System.Globalization;
using System.Text;
using MySqlConnector;

namespace VirtualEconomyIndex.Worker.Jobs.MoversJob;

/// <summary><see cref="IMoversStore"/> with parameterised statements through the singleton <see cref="MySqlDataSource"/> (rule 4).</summary>
internal sealed class MoversStore(MySqlDataSource dataSource) : IMoversStore
{
    private const string GamesStatement = "SELECT identifier FROM games ORDER BY identifier";

    private const string CandidatesStatement = """
        SELECT item.game_identifier, reference_price.variant_identifier, reference_price.price,
            reference_price.change_percent_24_hours, reference_price.change_percent_7_days, reference_price.change_percent_30_days
        FROM reference_prices AS reference_price
        JOIN item_variants AS variant ON variant.identifier = reference_price.variant_identifier
        JOIN items AS item ON item.identifier = variant.item_identifier
        JOIN games AS game ON game.identifier = item.game_identifier
        WHERE reference_price.price >= @minimumPrice
            AND (FIND_IN_SET(game.slug, @gamesWithTrades) > 0
                OR (reference_price.marketplace_count >= @minimumMarketplaces AND reference_price.liquidity_score >= @minimumLiquidityScore))
        """;

    private const string RarelyTradedStatement = """
        SELECT variant.identifier
        FROM games AS game
        JOIN items AS item ON item.game_identifier = game.identifier
        JOIN item_variants AS variant ON variant.item_identifier = item.identifier
        LEFT JOIN source_price_daily AS daily ON daily.variant_identifier = variant.identifier AND daily.price_date >= UTC_DATE() - INTERVAL 30 DAY
        WHERE game.slug = @gameSlug
        GROUP BY variant.identifier
        HAVING COUNT(DISTINCT daily.price_date) < @minimumTradedDays
            OR COALESCE(SUM(daily.price_amount * daily.volume), 0) / 30 < @minimumDailyTradedValue
        """;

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

    public async Task<IReadOnlyList<short>> ReadGameIdentifiersAsync(CancellationToken cancellationToken)
    {
        await using var connection = await dataSource.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        await using var command = connection.CreateCommand();
        command.CommandText = GamesStatement;
        var games = new List<short>();
        await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
        while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
        {
            games.Add(reader.GetInt16(0));
        }

        return games;
    }

    public async Task<IReadOnlyList<MoverCandidate>> ReadCandidatesAsync(MoversJobOptions options, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(options);
        await using var connection = await dataSource.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        await using var command = connection.CreateCommand();
        command.CommandText = CandidatesStatement;
        command.Parameters.AddWithValue("@minimumPrice", options.MinimumPrice);
        command.Parameters.AddWithValue("@gamesWithTrades", string.Join(',', options.MinimumTradedDays.Keys));
        command.Parameters.AddWithValue("@minimumMarketplaces", options.MinimumMarketplaces);
        command.Parameters.AddWithValue("@minimumLiquidityScore", options.MinimumLiquidityScore);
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
                reader.IsDBNull(5) ? null : reader.GetDecimal(5)));
        }

        await reader.CloseAsync().ConfigureAwait(false);
        var rarelyTraded = await ReadRarelyTradedAsync(connection, options, cancellationToken).ConfigureAwait(false);
        candidates.RemoveAll(candidate => rarelyTraded.Contains(candidate.VariantIdentifier));
        return candidates;
    }

    private static async Task<HashSet<int>> ReadRarelyTradedAsync(MySqlConnection connection, MoversJobOptions options, CancellationToken cancellationToken)
    {
        var variants = new HashSet<int>();
        foreach (var (gameSlug, days) in options.MinimumTradedDays)
        {
            await using var command = connection.CreateCommand();
            command.CommandText = RarelyTradedStatement;
            command.Parameters.AddWithValue("@gameSlug", gameSlug);
            command.Parameters.AddWithValue("@minimumTradedDays", days);
            command.Parameters.AddWithValue("@minimumDailyTradedValue", options.MinimumDailyTradedValue.GetValueOrDefault(gameSlug));
            await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
            while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
            {
                variants.Add(reader.GetInt32(0));
            }
        }

        return variants;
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
