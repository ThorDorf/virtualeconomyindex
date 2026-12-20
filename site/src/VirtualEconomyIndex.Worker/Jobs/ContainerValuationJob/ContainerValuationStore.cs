using System.Globalization;
using System.Text;
using MySqlConnector;

namespace VirtualEconomyIndex.Worker.Jobs.ContainerValuationJob;

/// <summary>
/// <see cref="IContainerValuationStore"/> with parameterised statements through the singleton <see cref="MySqlDataSource"/>
/// (rule 4). The statement texts hold only column names and parameter names; every value is a parameter.
/// </summary>
internal sealed class ContainerValuationStore(MySqlDataSource dataSource) : IContainerValuationStore
{
    private const int MaximumRowsPerStatement = 1000;

    private const string ContainersStatement = """
        SELECT container.identifier, container.item_identifier, item.default_variant_identifier, container.key_item_identifier,
            key_item.default_variant_identifier, container.attributes
        FROM containers AS container
        INNER JOIN items AS item ON item.identifier = container.item_identifier
        LEFT JOIN items AS key_item ON key_item.identifier = container.key_item_identifier
        ORDER BY container.identifier
        """;

    private const string ContentsStatement = """
        SELECT content.container_identifier, content.item_identifier, content.rarity_identifier, content.drop_probability, item.attributes
        FROM container_contents AS content
        INNER JOIN items AS item ON item.identifier = content.item_identifier
        ORDER BY content.container_identifier, content.item_identifier
        """;

    private const string OddsStatement = """
        SELECT container_identifier, rarity_identifier, probability
        FROM container_rarity_odds
        ORDER BY container_identifier, rarity_identifier
        """;

    /// <summary>
    /// Variants of every item that is a container, a key or a content item, with the reference price and the newest daily close
    /// on or after <c>@oldestCloseDate</c>.
    /// </summary>
    private const string VariantsStatement = """
        SELECT variant.identifier, variant.item_identifier, variant.attributes, price.price, close.price_date, close.close_price
        FROM item_variants AS variant
        LEFT JOIN reference_prices AS price ON price.variant_identifier = variant.identifier
        LEFT JOIN (
            SELECT daily.variant_identifier, daily.price_date, daily.close_price
            FROM reference_price_daily AS daily
            INNER JOIN (
                SELECT candidate.variant_identifier, MAX(candidate.price_date) AS price_date
                FROM reference_price_daily AS candidate
                WHERE candidate.price_date >= @oldestCloseDate AND candidate.close_price > 0
                GROUP BY candidate.variant_identifier
            ) AS newest ON newest.variant_identifier = daily.variant_identifier AND newest.price_date = daily.price_date
        ) AS close ON close.variant_identifier = variant.identifier
        WHERE variant.item_identifier IN (
            SELECT item_identifier FROM containers
            UNION SELECT key_item_identifier FROM containers WHERE key_item_identifier IS NOT NULL
            UNION SELECT item_identifier FROM container_contents)
        ORDER BY variant.identifier
        """;

    private const string UpsertPrefix = """
        INSERT INTO container_valuation_daily (container_identifier, valuation_date, expected_value, opening_cost, return_ratio,
            priced_content_share, calculated_at_utc)
        VALUES 
        """;

    private const string UpsertSuffix = """
         AS incoming
        ON DUPLICATE KEY UPDATE
            expected_value = incoming.expected_value,
            opening_cost = incoming.opening_cost,
            return_ratio = incoming.return_ratio,
            priced_content_share = incoming.priced_content_share,
            calculated_at_utc = incoming.calculated_at_utc
        """;

    public async Task<ContainerValuationInput> ReadAsync(DateOnly oldestCloseDate, CancellationToken cancellationToken)
    {
        await using var connection = await dataSource.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);

        var containers = new List<ContainerValuationContainer>();
        await using (var command = connection.CreateCommand())
        {
            command.CommandText = ContainersStatement;
            await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
            while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
            {
                containers.Add(new ContainerValuationContainer(
                    reader.GetInt32(0),
                    reader.GetInt32(1),
                    reader.IsDBNull(2) ? null : reader.GetInt32(2),
                    reader.IsDBNull(3) ? null : reader.GetInt32(3),
                    reader.IsDBNull(4) ? null : reader.GetInt32(4),
                    reader.IsDBNull(5) ? null : reader.GetString(5)));
            }
        }

        var contents = new List<ContainerValuationContent>();
        await using (var command = connection.CreateCommand())
        {
            command.CommandText = ContentsStatement;
            await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
            while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
            {
                contents.Add(new ContainerValuationContent(
                    reader.GetInt32(0),
                    reader.GetInt32(1),
                    reader.IsDBNull(2) ? null : reader.GetInt16(2),
                    reader.IsDBNull(3) ? null : reader.GetDecimal(3),
                    reader.IsDBNull(4) ? null : reader.GetString(4)));
            }
        }

        var odds = new List<ContainerValuationRarityOdds>();
        await using (var command = connection.CreateCommand())
        {
            command.CommandText = OddsStatement;
            await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
            while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
            {
                odds.Add(new ContainerValuationRarityOdds(reader.GetInt32(0), reader.GetInt16(1), reader.GetDecimal(2)));
            }
        }

        var variants = new List<ContainerValuationVariant>();
        await using (var command = connection.CreateCommand())
        {
            command.CommandText = VariantsStatement;
            command.Parameters.AddWithValue("@oldestCloseDate", oldestCloseDate.ToDateTime(TimeOnly.MinValue));
            await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
            while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
            {
                variants.Add(new ContainerValuationVariant(
                    reader.GetInt32(0),
                    reader.GetInt32(1),
                    reader.IsDBNull(2) ? null : reader.GetString(2),
                    reader.IsDBNull(3) ? null : reader.GetDecimal(3),
                    reader.IsDBNull(4) ? null : DateOnly.FromDateTime(reader.GetDateTime(4)),
                    reader.IsDBNull(5) ? null : reader.GetDecimal(5)));
            }
        }

        return new ContainerValuationInput(containers, contents, odds, variants);
    }

    public async Task UpsertAsync(IReadOnlyList<ContainerValuationRow> rows, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(rows);
        if (rows.Count == 0)
        {
            return;
        }

        await using var connection = await dataSource.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        await using var transaction = await connection.BeginTransactionAsync(cancellationToken).ConfigureAwait(false);
        for (var offset = 0; offset < rows.Count; offset += MaximumRowsPerStatement)
        {
            var batch = rows.Skip(offset).Take(MaximumRowsPerStatement).ToList();
            var text = new StringBuilder(UpsertPrefix);
            await using var command = connection.CreateCommand();
            command.Transaction = transaction;
            for (var index = 0; index < batch.Count; index++)
            {
                var row = batch[index];
                var suffix = index.ToString(CultureInfo.InvariantCulture);
                text.Append(index == 0 ? "(" : ", (")
                    .Append("@container").Append(suffix)
                    .Append(", @date").Append(suffix)
                    .Append(", @expected").Append(suffix)
                    .Append(", @cost").Append(suffix)
                    .Append(", @ratio").Append(suffix)
                    .Append(", @share").Append(suffix)
                    .Append(", @calculated").Append(suffix)
                    .Append(')');
                command.Parameters.AddWithValue("@container" + suffix, row.ContainerIdentifier);
                command.Parameters.AddWithValue("@date" + suffix, row.ValuationDate.ToDateTime(TimeOnly.MinValue));
                command.Parameters.AddWithValue("@expected" + suffix, row.ExpectedValue);
                command.Parameters.AddWithValue("@cost" + suffix, row.OpeningCost);
                command.Parameters.AddWithValue("@ratio" + suffix, row.ReturnRatio);
                command.Parameters.AddWithValue("@share" + suffix, row.PricedContentShare);
                command.Parameters.AddWithValue("@calculated" + suffix, row.CalculatedAtUtc);
            }

            text.Append(UpsertSuffix);
#pragma warning disable CA2100 // Column names and parameter names only; every value is a parameter.
            command.CommandText = text.ToString();
#pragma warning restore CA2100
            await command.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
        }

        await transaction.CommitAsync(cancellationToken).ConfigureAwait(false);
    }
}
