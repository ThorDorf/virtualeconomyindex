using System.Globalization;
using System.Text;
using MySqlConnector;
using VirtualEconomyIndex.Domain.Indexes;

namespace VirtualEconomyIndex.Worker.Jobs.MoversJob;

/// <summary>
/// <see cref="IMoversStore"/> with parameterised statements through the singleton <see cref="MySqlDataSource"/> (rule 4). The
/// statement texts hold only column names and parameter names; every value is a parameter.
/// </summary>
internal sealed class MoversStore(MySqlDataSource dataSource) : IMoversStore
{
    private const string GamesStatement = "SELECT identifier FROM games ORDER BY identifier";

    private const string CandidatesStatement = """
        SELECT current_price.variant_identifier, current_price.price, current_price.marketplace_count, current_price.liquidity_score,
            current_price.change_percent_24_hours, current_price.change_percent_7_days, current_price.change_percent_30_days
        FROM reference_prices AS current_price
        INNER JOIN item_variants AS variant ON variant.identifier = current_price.variant_identifier
        WHERE variant.game_identifier = @gameIdentifier AND current_price.price IS NOT NULL
        ORDER BY current_price.variant_identifier
        """;

    private const string ReadSnapshotStatement = """
        SELECT position, variant_identifier, price, previous_price, change_percent, calculated_at_utc
        FROM movers_snapshots
        WHERE game_identifier = @gameIdentifier AND window_key = @windowKey AND direction = @direction
        ORDER BY position
        """;

    private const string DeleteStatement = """
        DELETE FROM movers_snapshots
        WHERE game_identifier = @gameIdentifier AND window_key = @windowKey AND direction = @direction
        """;

    private const string InsertPrefix = """
        INSERT INTO movers_snapshots (created_at_utc, game_identifier, window_key, direction, position, variant_identifier,
            price, previous_price, change_percent, calculated_at_utc)
        VALUES 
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

    public async Task<IReadOnlyList<MoversCandidate>> ReadCandidatesAsync(short gameIdentifier, CancellationToken cancellationToken)
    {
        await using var connection = await dataSource.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        await using var command = connection.CreateCommand();
#pragma warning disable CA2100 // Constant statement with parameters only.
        command.CommandText = CandidatesStatement;
#pragma warning restore CA2100
        command.Parameters.AddWithValue("@gameIdentifier", gameIdentifier);

        var candidates = new List<MoversCandidate>();
        await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
        while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
        {
            candidates.Add(new MoversCandidate(
                reader.GetInt32(0),
                reader.GetDecimal(1),
                Convert.ToInt32(reader.GetValue(2), CultureInfo.InvariantCulture),
                reader.IsDBNull(3) ? null : Convert.ToInt32(reader.GetValue(3), CultureInfo.InvariantCulture),
                reader.IsDBNull(4) ? null : reader.GetDecimal(4),
                reader.IsDBNull(5) ? null : reader.GetDecimal(5),
                reader.IsDBNull(6) ? null : reader.GetDecimal(6)));
        }

        return candidates;
    }

    public async Task<bool> ReplaceSnapshotAsync(
        short gameIdentifier,
        string windowKey,
        MoversDirection direction,
        IReadOnlyList<MoversEntry> entries,
        DateTime calculatedAtUtc,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(windowKey);
        ArgumentNullException.ThrowIfNull(entries);

        await using var connection = await dataSource.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        await using var transaction = await connection.BeginTransactionAsync(cancellationToken).ConfigureAwait(false);

        if (await IsUnchangedAsync(connection, transaction, gameIdentifier, windowKey, direction, entries, calculatedAtUtc, cancellationToken).ConfigureAwait(false))
        {
            await transaction.RollbackAsync(cancellationToken).ConfigureAwait(false);
            return false;
        }

        await using (var delete = CreateKeyCommand(connection, transaction, DeleteStatement, gameIdentifier, windowKey, direction))
        {
            await delete.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
        }

        if (entries.Count > 0)
        {
            await using var insert = BuildInsertCommand(connection, transaction, gameIdentifier, windowKey, direction, entries, calculatedAtUtc);
            await insert.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
        }

        await transaction.CommitAsync(cancellationToken).ConfigureAwait(false);
        return true;
    }

    /// <summary>One multi-row <c>INSERT</c> with one parameter per value; <c>created_at_utc</c> is the calculation time.</summary>
    internal static MySqlCommand BuildInsertCommand(
        MySqlConnection connection,
        MySqlTransaction? transaction,
        short gameIdentifier,
        string windowKey,
        MoversDirection direction,
        IReadOnlyList<MoversEntry> entries,
        DateTime calculatedAtUtc)
    {
        var text = new StringBuilder(InsertPrefix, InsertPrefix.Length + (entries.Count * 160));
        var command = new MySqlCommand { Connection = connection, Transaction = transaction };
        command.Parameters.Add(new MySqlParameter("@gameIdentifier", MySqlDbType.Int16) { Value = gameIdentifier });
        command.Parameters.Add(new MySqlParameter("@windowKey", MySqlDbType.VarChar) { Value = windowKey });
        command.Parameters.Add(new MySqlParameter("@direction", MySqlDbType.VarChar) { Value = direction.ToString() });
        command.Parameters.Add(new MySqlParameter("@calculatedAtUtc", MySqlDbType.DateTime) { Value = calculatedAtUtc });

        for (var index = 0; index < entries.Count; index++)
        {
            var entry = entries[index];
            if (index > 0)
            {
                text.Append(", ");
            }

            text.Append("(@calculatedAtUtc, @gameIdentifier, @windowKey, @direction, ");
            AppendParameter(command, text, "position", index, entry.Position, MySqlDbType.Int16);
            text.Append(", ");
            AppendParameter(command, text, "variant", index, entry.VariantIdentifier, MySqlDbType.Int32);
            text.Append(", ");
            AppendParameter(command, text, "price", index, entry.Price, MySqlDbType.NewDecimal);
            text.Append(", ");
            AppendParameter(command, text, "previousPrice", index, entry.PreviousPrice, MySqlDbType.NewDecimal);
            text.Append(", ");
            AppendParameter(command, text, "changePercent", index, entry.ChangePercent, MySqlDbType.NewDecimal);
            text.Append(", @calculatedAtUtc)");
        }

#pragma warning disable CA2100 // Only parameter names and constants are concatenated; every value is a parameter.
        command.CommandText = text.ToString();
#pragma warning restore CA2100
        return command;
    }

    private static async Task<bool> IsUnchangedAsync(
        MySqlConnection connection,
        MySqlTransaction transaction,
        short gameIdentifier,
        string windowKey,
        MoversDirection direction,
        IReadOnlyList<MoversEntry> entries,
        DateTime calculatedAtUtc,
        CancellationToken cancellationToken)
    {
        await using var command = CreateKeyCommand(connection, transaction, ReadSnapshotStatement, gameIdentifier, windowKey, direction);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
        var index = 0;
        while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
        {
            if (index >= entries.Count)
            {
                return false;
            }

            var entry = entries[index];
            if (reader.GetInt16(0) != entry.Position
                || reader.GetInt32(1) != entry.VariantIdentifier
                || reader.GetDecimal(2) != entry.Price
                || reader.GetDecimal(3) != entry.PreviousPrice
                || reader.GetDecimal(4) != entry.ChangePercent
                || reader.GetDateTime(5) != calculatedAtUtc)
            {
                return false;
            }

            index++;
        }

        return index == entries.Count;
    }

    private static MySqlCommand CreateKeyCommand(
        MySqlConnection connection,
        MySqlTransaction transaction,
        string statement,
        short gameIdentifier,
        string windowKey,
        MoversDirection direction)
    {
        var command = connection.CreateCommand();
        command.Transaction = transaction;
#pragma warning disable CA2100 // Constant statements with parameters only.
        command.CommandText = statement;
#pragma warning restore CA2100
        command.Parameters.AddWithValue("@gameIdentifier", gameIdentifier);
        command.Parameters.AddWithValue("@windowKey", windowKey);
        command.Parameters.AddWithValue("@direction", direction.ToString());
        return command;
    }

    private static void AppendParameter(MySqlCommand command, StringBuilder text, string name, int index, object value, MySqlDbType type)
    {
        var parameterName = string.Create(CultureInfo.InvariantCulture, $"@{name}{index}");
        text.Append(parameterName);
        command.Parameters.Add(new MySqlParameter(parameterName, type) { Value = value });
    }
}
