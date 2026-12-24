using System.Text.Json;
using MySqlConnector;

namespace VirtualEconomyIndex.Worker.Jobs.ReferencePriceJob.Evidence;

/// <summary><see cref="IPriceEvidenceStore"/> through the singleton <see cref="MySqlDataSource"/> (rule 4).</summary>
internal sealed class PriceEvidenceStore(MySqlDataSource dataSource) : IPriceEvidenceStore
{
    private const string VariantsStatement = """
        SELECT variant.identifier, game.slug, variant.market_hash_name, current_price.price
        FROM item_variants AS variant
        INNER JOIN games AS game ON game.identifier = variant.game_identifier
        LEFT JOIN reference_prices AS current_price ON current_price.variant_identifier = variant.identifier
        WHERE variant.identifier BETWEEN @firstVariantIdentifier AND @lastVariantIdentifier
        """;

    private const string AverageSalesStatement = """
        SELECT sale.variant_identifier, AVG(sale.price_amount)
        FROM JSON_TABLE(@variantIdentifiers, '$[*]' COLUMNS (identifier INT PATH '$')) AS requested
        INNER JOIN source_price_daily AS sale ON sale.variant_identifier = requested.identifier
        WHERE sale.price_date >= @sinceDate AND sale.price_amount > 0
        GROUP BY sale.variant_identifier
        """;

    /// <summary>Statistics of the last days only: when their source stops, old ones do not speak against new prices.</summary>
    private const string MedianSalesStatement = """
        SELECT statistic.variant_identifier, MAX(statistic.median_price)
        FROM source_sales_statistics AS statistic
        WHERE statistic.variant_identifier BETWEEN @firstVariantIdentifier AND @lastVariantIdentifier
            AND statistic.window_days = 90
            AND statistic.volume >= @minimumSales
            AND statistic.median_price > 0
            AND statistic.currency_code = 'USD'
            AND statistic.observed_at_utc >= UTC_TIMESTAMP() - INTERVAL 7 DAY
        GROUP BY statistic.variant_identifier
        """;

    private const string CheapestAsksStatement = """
        SELECT variant.market_hash_name, MIN(summary.lowest_price)
        FROM item_variants AS variant
        INNER JOIN games AS game ON game.identifier = variant.game_identifier AND game.slug = @gameSlug
        INNER JOIN marketplace_listing_summaries AS summary ON summary.variant_identifier = variant.identifier
        INNER JOIN marketplaces AS marketplace ON marketplace.identifier = summary.marketplace_identifier AND marketplace.includes_in_reference_price = 1
        WHERE variant.market_hash_name LIKE @namePattern
            AND summary.lowest_price > 0
            AND summary.last_seen_at_utc >= @sinceUtc
            AND (summary.quantity IS NULL OR summary.quantity >= 1)
        GROUP BY variant.market_hash_name
        """;

    private const string AskAtStatement = """
        SELECT observation.price
        FROM price_observations AS observation
        WHERE observation.variant_identifier = @variantIdentifier
            AND observation.marketplace_identifier = @marketplaceIdentifier
            AND observation.observed_at_utc <= @atUtc
        ORDER BY observation.observed_at_utc DESC
        LIMIT 1
        """;

    public async Task<IReadOnlyDictionary<int, PriceEvidenceVariant>> ReadVariantsAsync(
        int firstVariantIdentifier,
        int lastVariantIdentifier,
        CancellationToken cancellationToken)
    {
        await using var connection = await dataSource.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        await using var command = connection.CreateCommand();
        command.CommandText = VariantsStatement;
        command.Parameters.AddWithValue("@firstVariantIdentifier", firstVariantIdentifier);
        command.Parameters.AddWithValue("@lastVariantIdentifier", lastVariantIdentifier);

        var variants = new Dictionary<int, PriceEvidenceVariant>();
        await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
        while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
        {
            variants[reader.GetInt32(0)] = new PriceEvidenceVariant(
                reader.GetString(1),
                reader.IsDBNull(2) ? null : reader.GetString(2),
                reader.IsDBNull(3) ? null : reader.GetDecimal(3));
        }

        return variants;
    }

    public async Task<IReadOnlyDictionary<int, decimal>> ReadAverageSalesAsync(
        IReadOnlyCollection<int> variantIdentifiers,
        DateOnly sinceDate,
        CancellationToken cancellationToken)
    {
        await using var connection = await dataSource.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        await using var command = connection.CreateCommand();
        command.CommandText = AverageSalesStatement;
        command.Parameters.AddWithValue("@variantIdentifiers", JsonSerializer.Serialize(variantIdentifiers));
        command.Parameters.AddWithValue("@sinceDate", sinceDate.ToDateTime(TimeOnly.MinValue));

        var averages = new Dictionary<int, decimal>();
        await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
        while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
        {
            averages[reader.GetInt32(0)] = reader.GetDecimal(1);
        }

        return averages;
    }

    public async Task<IReadOnlyDictionary<int, decimal>> ReadMedianSalesAsync(
        int firstVariantIdentifier,
        int lastVariantIdentifier,
        int minimumSales,
        CancellationToken cancellationToken)
    {
        await using var connection = await dataSource.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        await using var command = connection.CreateCommand();
        command.CommandText = MedianSalesStatement;
        command.Parameters.AddWithValue("@firstVariantIdentifier", firstVariantIdentifier);
        command.Parameters.AddWithValue("@lastVariantIdentifier", lastVariantIdentifier);
        command.Parameters.AddWithValue("@minimumSales", minimumSales);

        var medians = new Dictionary<int, decimal>();
        await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
        while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
        {
            medians[reader.GetInt32(0)] = reader.GetDecimal(1);
        }

        return medians;
    }

    public async Task<IReadOnlyDictionary<string, decimal>> ReadCheapestAsksAsync(string gameSlug, string nameStart, DateTime sinceUtc, CancellationToken cancellationToken)
    {
        await using var connection = await dataSource.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        await using var command = connection.CreateCommand();
        command.CommandText = CheapestAsksStatement;
        command.Parameters.AddWithValue("@gameSlug", gameSlug);
        command.Parameters.AddWithValue("@namePattern", nameStart.Replace("\\", "\\\\", StringComparison.Ordinal).Replace("%", "\\%", StringComparison.Ordinal).Replace("_", "\\_", StringComparison.Ordinal) + "%");
        command.Parameters.AddWithValue("@sinceUtc", sinceUtc);

        var asks = new Dictionary<string, decimal>(StringComparer.Ordinal);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
        while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
        {
            asks[reader.GetString(0)] = reader.GetDecimal(1);
        }

        return asks;
    }

    public async Task<decimal?> ReadAskAtAsync(int variantIdentifier, short marketplaceIdentifier, DateTime atUtc, CancellationToken cancellationToken)
    {
        await using var connection = await dataSource.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        await using var command = connection.CreateCommand();
        command.CommandText = AskAtStatement;
        command.Parameters.AddWithValue("@variantIdentifier", variantIdentifier);
        command.Parameters.AddWithValue("@marketplaceIdentifier", marketplaceIdentifier);
        command.Parameters.AddWithValue("@atUtc", atUtc);
        return await command.ExecuteScalarAsync(cancellationToken).ConfigureAwait(false) is decimal price ? price : null;
    }
}
