using System.Globalization;
using System.Text.Json;
using Microsoft.Extensions.Options;
using MySqlConnector;
using VirtualEconomyIndex.Worker.Jobs.ReferencePriceJob;

namespace VirtualEconomyIndex.Worker.Jobs.PriceDayRecoveryJob;

/// <summary><see cref="IPriceDayRecoveryStore"/> with parameterised statements through the singleton <see cref="MySqlDataSource"/> (rule 4).</summary>
internal sealed class PriceDayRecoveryStore(
    MySqlDataSource dataSource,
    IOptions<PriceDayRecoveryJobOptions> options,
    IOptions<ReferencePriceJobOptions> referencePriceOptions) : IPriceDayRecoveryStore
{
    private const string AsksStatement = """
        SELECT observation.variant_identifier, observation.marketplace_identifier, observation.price, observation.quantity,
            marketplace.marketplace_type = 'InGameExchange', FIND_IN_SET(marketplace.slug, @sharedOfferSlugs) > 0
        FROM (
            SELECT variant_identifier, marketplace_identifier, price, quantity,
                ROW_NUMBER() OVER (PARTITION BY variant_identifier, marketplace_identifier ORDER BY observed_at_utc DESC) AS position_from_last
            FROM price_observations FORCE INDEX (PRIMARY)
            WHERE variant_identifier BETWEEN @firstVariant AND @lastVariant AND observed_at_utc < @momentUtc
        ) AS observation
        INNER JOIN marketplaces AS marketplace ON marketplace.identifier = observation.marketplace_identifier
        INNER JOIN item_variants AS variant ON variant.identifier = observation.variant_identifier
        INNER JOIN games AS game ON game.identifier = variant.game_identifier
        WHERE observation.position_from_last = 1
            AND observation.price IS NOT NULL
            AND (observation.quantity IS NULL OR observation.quantity >= 1)
            AND marketplace.includes_in_reference_price = 1
            AND marketplace.is_displayed = 1
            AND FIND_IN_SET(observation.marketplace_identifier, @marketplaces) > 0
            AND FIND_IN_SET(game.slug, @excludedGames) = 0
        ORDER BY observation.variant_identifier, observation.marketplace_identifier
        """;

    private const string InsertStatement = """
        INSERT IGNORE INTO reference_price_hourly (variant_identifier, bucket_start_utc, price, marketplace_count, total_quantity)
        SELECT recovered.variant_identifier, @bucketStartUtc, recovered.price, recovered.marketplace_count, recovered.total_quantity
        FROM JSON_TABLE(@prices, '$[*]' COLUMNS (
            variant_identifier INT PATH '$[0]', price DECIMAL(18,4) PATH '$[1]', marketplace_count TINYINT PATH '$[2]', total_quantity INT PATH '$[3]')) AS recovered
        INNER JOIN reference_prices AS current_price ON current_price.variant_identifier = recovered.variant_identifier AND current_price.price IS NOT NULL
        """;

    public async Task<int> ReadLastVariantAsync(CancellationToken cancellationToken)
    {
        await using var connection = await dataSource.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        await using var command = connection.CreateCommand();
        command.CommandText = "SELECT COALESCE(MAX(identifier), 0) FROM item_variants";
        return Convert.ToInt32(await command.ExecuteScalarAsync(cancellationToken).ConfigureAwait(false), CultureInfo.InvariantCulture);
    }

    public async Task<IReadOnlyList<short>> ReadActiveMarketplacesAsync(DateTime fromUtc, DateTime toUtc, CancellationToken cancellationToken)
    {
        await using var connection = await dataSource.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        await using var command = connection.CreateCommand();
        command.CommandText = "SELECT DISTINCT marketplace_identifier FROM price_observations FORCE INDEX (ix_price_observations_observed_at_utc) WHERE observed_at_utc >= @fromUtc AND observed_at_utc < @toUtc";
        command.Parameters.AddWithValue("@fromUtc", fromUtc);
        command.Parameters.AddWithValue("@toUtc", toUtc);
        var marketplaces = new List<short>();
        await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
        while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
        {
            marketplaces.Add(reader.GetInt16(0));
        }

        return marketplaces;
    }

    public async Task<IReadOnlyList<ReferencePriceAskRow>> ReadAsksAtAsync(
        DateTime momentUtc, IReadOnlyList<short> marketplaces, int firstVariant, int lastVariant, CancellationToken cancellationToken)
    {
        await using var connection = await dataSource.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        await using var command = connection.CreateCommand();
        command.CommandText = AsksStatement;
        command.Parameters.AddWithValue("@momentUtc", momentUtc);
        command.Parameters.AddWithValue("@firstVariant", firstVariant);
        command.Parameters.AddWithValue("@lastVariant", lastVariant);
        command.Parameters.AddWithValue("@marketplaces", string.Join(',', marketplaces));
        command.Parameters.AddWithValue("@excludedGames", string.Join(',', options.Value.ExcludedGames));
        command.Parameters.AddWithValue("@sharedOfferSlugs", string.Join(',', referencePriceOptions.Value.MarketplacesWithSharedOffers));
        var asks = new List<ReferencePriceAskRow>();
        await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
        while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
        {
            asks.Add(new ReferencePriceAskRow(
                reader.GetInt32(0),
                reader.GetInt16(1),
                reader.GetDecimal(2),
                reader.IsDBNull(3) ? null : reader.GetInt32(3),
                null,
                momentUtc,
                reader.GetInt32(4) == 1,
                reader.GetInt32(5) == 1));
        }

        return asks;
    }

    public async Task<int> InsertHourlyPricesAsync(DateTime bucketStartUtc, IReadOnlyList<ReferencePriceRow> prices, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(prices);
        if (prices.Count == 0)
        {
            return 0;
        }

        await using var connection = await dataSource.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        await using var command = connection.CreateCommand();
        command.CommandText = InsertStatement;
        command.Parameters.AddWithValue("@bucketStartUtc", bucketStartUtc);
        command.Parameters.AddWithValue("@prices", JsonSerializer.Serialize(prices.Select(row => new object?[] { row.VariantIdentifier, row.Price, row.MarketplaceCount, row.TotalQuantity })));
        return await command.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
    }
}
