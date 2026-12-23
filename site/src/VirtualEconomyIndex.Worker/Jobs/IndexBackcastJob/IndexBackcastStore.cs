using System.Globalization;
using System.Text;
using MySqlConnector;

namespace VirtualEconomyIndex.Worker.Jobs.IndexBackcastJob;

/// <summary><see cref="IIndexBackcastStore"/> with parameterised statements through the singleton <see cref="MySqlDataSource"/> (rule 4).</summary>
public sealed class IndexBackcastStore(MySqlDataSource dataSource) : IIndexBackcastStore
{
    private const string IndexesStatement = """
        SELECT market_index.identifier, market_index.slug, market_index.divisor, market_index.base_value,
            (SELECT MIN(daily_value.period_start_utc) FROM index_values AS daily_value
                WHERE daily_value.index_identifier = market_index.identifier AND daily_value.granularity = 'Daily')
        FROM indexes AS market_index
        WHERE market_index.status = 'Live' AND market_index.identifier >= @fromIdentifier
        ORDER BY market_index.identifier
        """;

    /// <summary>Only days before the constitution are written again; from that day on the values are the closes of the index itself.</summary>
    private const string UpdateSuffix = """
         AS incoming
        ON DUPLICATE KEY UPDATE
            value = IF(index_values.period_start_utc < @constitutionDay, incoming.value, index_values.value),
            open_value = IF(index_values.period_start_utc < @constitutionDay, incoming.open_value, index_values.open_value),
            high_value = IF(index_values.period_start_utc < @constitutionDay, incoming.high_value, index_values.high_value),
            low_value = IF(index_values.period_start_utc < @constitutionDay, incoming.low_value, index_values.low_value),
            coverage_percent = IF(index_values.period_start_utc < @constitutionDay, incoming.coverage_percent, index_values.coverage_percent),
            constituent_count = IF(index_values.period_start_utc < @constitutionDay, incoming.constituent_count, index_values.constituent_count)
        """;

    private const string FirstConstituentsStatement = """
        SELECT constituent.variant_identifier, constituent.effective_from_date, constituent.effective_to_date IS NULL, constituent.units, constituent.weight
        FROM index_constituents AS constituent
        WHERE constituent.index_identifier = @indexIdentifier
            AND constituent.effective_from_date = (
                SELECT MIN(earliest.effective_from_date) FROM index_constituents AS earliest WHERE earliest.index_identifier = @indexIdentifier)
        ORDER BY constituent.position, constituent.variant_identifier
        """;

    public async Task<IReadOnlyList<BackcastIndex>> ReadIndexesAsync(short fromIdentifier, CancellationToken cancellationToken) =>
        await ReadAsync(
            IndexesStatement,
            command => command.Parameters.AddWithValue("@fromIdentifier", fromIdentifier),
            reader => new BackcastIndex(
                reader.GetInt16(0),
                reader.GetString(1),
                reader.GetDecimal(2),
                reader.GetDecimal(3),
                reader.IsDBNull(4) ? null : DateOnly.FromDateTime(reader.GetDateTime(4))),
            cancellationToken).ConfigureAwait(false);

    public async Task<IReadOnlyList<FirstConstituent>> ReadFirstConstituentsAsync(short indexIdentifier, CancellationToken cancellationToken) =>
        await ReadAsync(
            FirstConstituentsStatement,
            command => command.Parameters.AddWithValue("@indexIdentifier", indexIdentifier),
            reader => new FirstConstituent(
                reader.GetInt32(0),
                DateOnly.FromDateTime(reader.GetDateTime(1)),
                Convert.ToInt32(reader.GetValue(2), CultureInfo.InvariantCulture) != 0,
                reader.GetDecimal(3),
                reader.GetDecimal(4)),
            cancellationToken).ConfigureAwait(false);

    public async Task<IReadOnlyList<VariantClose>> ReadClosesAsync(
        IReadOnlyList<int> variantIdentifiers,
        DateOnly fromDay,
        DateOnly toDay,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(variantIdentifiers);
        if (variantIdentifiers.Count == 0)
        {
            return [];
        }

        var names = string.Join(", ", Enumerable.Range(0, variantIdentifiers.Count).Select(index => string.Create(CultureInfo.InvariantCulture, $"@variant{index}")));
        var statement = $"""
            SELECT daily.variant_identifier, daily.price_date, daily.close_price
            FROM reference_price_daily AS daily
            WHERE daily.variant_identifier IN ({names}) AND daily.price_date BETWEEN @fromDay AND @toDay AND daily.close_price > 0
            UNION ALL
            SELECT variant.identifier, earlier.price_date, earlier.close_price
            FROM item_variants AS variant
            JOIN LATERAL (
                SELECT daily.price_date, daily.close_price
                FROM reference_price_daily AS daily
                WHERE daily.variant_identifier = variant.identifier AND daily.price_date < @fromDay AND daily.close_price > 0
                ORDER BY daily.price_date DESC
                LIMIT 1
            ) AS earlier ON TRUE
            WHERE variant.identifier IN ({names})
            """;
        return await ReadAsync(
            statement,
            command =>
            {
                command.Parameters.AddWithValue("@fromDay", fromDay.ToDateTime(TimeOnly.MinValue));
                command.Parameters.AddWithValue("@toDay", toDay.ToDateTime(TimeOnly.MinValue));
                for (var index = 0; index < variantIdentifiers.Count; index++)
                {
                    command.Parameters.AddWithValue(string.Create(CultureInfo.InvariantCulture, $"@variant{index}"), variantIdentifiers[index]);
                }
            },
            reader => new VariantClose(reader.GetInt32(0), DateOnly.FromDateTime(reader.GetDateTime(1)), reader.GetDecimal(2)),
            cancellationToken).ConfigureAwait(false);
    }

    public async Task InsertAsync(short indexIdentifier, IReadOnlyList<BackcastIndexValue> values, DateOnly constitutionDay, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(values);
        if (values.Count == 0)
        {
            return;
        }

        await using var connection = await dataSource.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        await using var command = connection.CreateCommand();
        var statement = new StringBuilder(
            "INSERT INTO index_values (index_identifier, granularity, period_start_utc, value, open_value, high_value, low_value, coverage_percent, constituent_count, is_final) VALUES ");
        command.Parameters.AddWithValue("@indexIdentifier", indexIdentifier);
        command.Parameters.AddWithValue("@constitutionDay", constitutionDay.ToDateTime(TimeOnly.MinValue));
        for (var index = 0; index < values.Count; index++)
        {
            statement
                .Append(index == 0 ? string.Empty : ", ")
                .Append(CultureInfo.InvariantCulture, $"(@indexIdentifier, 'Daily', @d{index}, @v{index}, @v{index}, @v{index}, @v{index}, @c{index}, @n{index}, 1)");
            command.Parameters.AddWithValue(string.Create(CultureInfo.InvariantCulture, $"@d{index}"), values[index].Day.ToDateTime(TimeOnly.MinValue));
            command.Parameters.AddWithValue(string.Create(CultureInfo.InvariantCulture, $"@v{index}"), values[index].Value);
            command.Parameters.AddWithValue(string.Create(CultureInfo.InvariantCulture, $"@c{index}"), values[index].CoveragePercent);
            command.Parameters.AddWithValue(string.Create(CultureInfo.InvariantCulture, $"@n{index}"), values[index].ConstituentCount);
        }

#pragma warning disable CA2100 // Fixed SQL and generated parameter names; every value is a parameter.
        command.CommandText = statement.Append(UpdateSuffix).ToString();
#pragma warning restore CA2100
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
