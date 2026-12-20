using System.Globalization;
using MySqlConnector;

namespace VirtualEconomyIndex.Worker.Jobs.IndexDefinitions.VeiCs2100;

/// <summary>
/// <see cref="IVeiCs2100Store"/> with parameterised statements through the singleton <see cref="MySqlDataSource"/>. The statement
/// texts hold only column names and parameter names; every value is a parameter.
/// </summary>
internal sealed class VeiCs2100Store(MySqlDataSource dataSource) : IVeiCs2100Store
{
    private const string HasConstituentsStatement = "SELECT EXISTS (SELECT 1 FROM index_constituents WHERE index_identifier = @indexIdentifier)";

    private const string VariantsPrefix = """
        SELECT variant.identifier, variant.item_identifier, variant.attributes, price.liquidity_score
        FROM item_variants AS variant
        INNER JOIN items AS item ON item.identifier = variant.item_identifier
        INNER JOIN item_classes AS item_class ON item_class.identifier = item.item_class_identifier
        INNER JOIN games AS game ON game.identifier = item.game_identifier
        INNER JOIN reference_prices AS price ON price.variant_identifier = variant.identifier
        WHERE game.slug = @gameSlug AND item_class.class_key IN (
        """;

    private const string VariantsSuffix = ") ORDER BY variant.identifier";

    private const string DaysPrefix = """
        SELECT daily.variant_identifier, daily.price_date, daily.marketplace_count, daily.close_price, daily.total_quantity
        FROM reference_price_daily AS daily
        INNER JOIN item_variants AS variant ON variant.identifier = daily.variant_identifier
        INNER JOIN items AS item ON item.identifier = variant.item_identifier
        INNER JOIN item_classes AS item_class ON item_class.identifier = item.item_class_identifier
        INNER JOIN games AS game ON game.identifier = item.game_identifier
        WHERE game.slug = @gameSlug AND daily.price_date BETWEEN @firstDate AND @lastDate AND item_class.class_key IN (
        """;

    private const string DaysSuffix = ") ORDER BY daily.variant_identifier, daily.price_date";

    public async Task<bool> HasConstituentsAsync(short indexIdentifier, CancellationToken cancellationToken)
    {
        await using var connection = await dataSource.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        await using var command = connection.CreateCommand();
        command.CommandText = HasConstituentsStatement;
        command.Parameters.AddWithValue("@indexIdentifier", indexIdentifier);
        var result = await command.ExecuteScalarAsync(cancellationToken).ConfigureAwait(false);
        return Convert.ToInt64(result, CultureInfo.InvariantCulture) != 0;
    }

    public async Task<(IReadOnlyList<VeiCs2100Variant> Variants, IReadOnlyList<VeiCs2100Day> Days)> ReadAsync(
        string gameSlug,
        IReadOnlyList<string> itemClassKeys,
        DateOnly firstDate,
        DateOnly lastDate,
        CancellationToken cancellationToken)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(gameSlug);
        ArgumentNullException.ThrowIfNull(itemClassKeys);

        if (itemClassKeys.Count == 0)
        {
            return ([], []);
        }

        var placeholders = string.Join(", ", itemClassKeys.Select((_, position) => "@classKey" + position.ToString(CultureInfo.InvariantCulture)));

        await using var connection = await dataSource.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);

        var variants = new List<VeiCs2100Variant>();
        await using (var command = connection.CreateCommand())
        {
#pragma warning disable CA2100 // The text holds only fixed SQL and generated parameter names.
            command.CommandText = VariantsPrefix + placeholders + VariantsSuffix;
#pragma warning restore CA2100
            AddClassParameters(command, gameSlug, itemClassKeys);
            await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
            while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
            {
                variants.Add(new VeiCs2100Variant(
                    reader.GetInt32(0),
                    reader.GetInt32(1),
                    reader.IsDBNull(2) ? null : reader.GetString(2),
                    reader.IsDBNull(3) ? null : Convert.ToInt32(reader.GetValue(3), CultureInfo.InvariantCulture)));
            }
        }

        var days = new List<VeiCs2100Day>();
        await using (var command = connection.CreateCommand())
        {
#pragma warning disable CA2100 // The text holds only fixed SQL and generated parameter names.
            command.CommandText = DaysPrefix + placeholders + DaysSuffix;
#pragma warning restore CA2100
            AddClassParameters(command, gameSlug, itemClassKeys);
            command.Parameters.AddWithValue("@firstDate", firstDate.ToDateTime(TimeOnly.MinValue));
            command.Parameters.AddWithValue("@lastDate", lastDate.ToDateTime(TimeOnly.MinValue));
            await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
            while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
            {
                days.Add(new VeiCs2100Day(
                    reader.GetInt32(0),
                    DateOnly.FromDateTime(reader.GetDateTime(1)),
                    Convert.ToInt32(reader.GetValue(2), CultureInfo.InvariantCulture),
                    reader.IsDBNull(3) ? null : reader.GetDecimal(3),
                    reader.GetInt32(4)));
            }
        }

        return (variants, days);
    }

    private static void AddClassParameters(MySqlCommand command, string gameSlug, IReadOnlyList<string> itemClassKeys)
    {
        command.Parameters.AddWithValue("@gameSlug", gameSlug);
        for (var position = 0; position < itemClassKeys.Count; position++)
        {
            command.Parameters.AddWithValue("@classKey" + position.ToString(CultureInfo.InvariantCulture), itemClassKeys[position]);
        }
    }
}
