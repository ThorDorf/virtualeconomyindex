using System.Globalization;
using System.Text;
using Microsoft.Extensions.Options;
using MySqlConnector;
using VirtualEconomyIndex.Ingestion.Connectors.PathOfExile;
using VirtualEconomyIndex.Worker.Jobs.CollectedHistoryLoadJob;
using VirtualEconomyIndex.Worker.Jobs.HistoryBackcastJob;

namespace VirtualEconomyIndex.Worker.Jobs.PathOfExileHistoryImportJob;

/// <summary>
/// Completes the graphs of the currency exchange: the days before our first own price, which <see cref="HistoryBackcastJob"/> would
/// reach hours later, and the hours in which this site did not run.
/// </summary>
public sealed class PathOfExileGraphs(
    MySqlDataSource dataSource,
    PathOfExileHourStore hourStore,
    CollectedHistoryStore historyStore,
    HistoryBackcastCalculator calculator,
    IOptionsMonitor<PathOfExileOptions> pathOfExileOptions,
    TimeProvider timeProvider)
{
    private const int PriceDecimalPlaces = 4;
    private const int RowsPerStatement = 1000;

    private const string FilledHoursStatement = """
        SELECT bucket_start_utc FROM reference_price_hourly WHERE variant_identifier = @variant AND bucket_start_utc >= @fromUtc
        """;

    /// <summary>
    /// Writes the prices of the published hours that <c>reference_price_hourly</c> lacks, from what the connector has read already. The
    /// trades of an hour are the price at its end. An hour is missing when Divine Orb, which trades in every hour, has no price in it;
    /// a price of our own is never replaced. Returns the number of hours.
    /// </summary>
    public async Task<int> FillMissingHoursAsync(string connectorName, IReadOnlyDictionary<string, int> variants, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(variants);
        var settings = pathOfExileOptions.Get(connectorName);
        if (!variants.TryGetValue(settings.SecondReferenceItem, out var probe))
        {
            return 0;
        }

        var nowUtc = timeProvider.GetUtcNow().UtcDateTime;
        var firstHourUtc = nowUtc.Date.AddHours(nowUtc.Hour - settings.WindowHours);
        await using var connection = await dataSource.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        var filled = await ReadFilledHoursAsync(connection, probe, firstHourUtc, cancellationToken).ConfigureAwait(false);
        var missing = hourStore.Read(connectorName, settings.League, firstHourUtc)
            .Where(hour => !filled.Contains(hour.StartsAtUtc.AddHours(1)))
            .ToList();
        foreach (var hour in missing)
        {
            var prices = hour.Items
                .Where(item => variants.ContainsKey(item.Key))
                .Select(item => (Variant: variants[item.Key], Price: Math.Round(item.Value.Price, PriceDecimalPlaces, MidpointRounding.AwayFromZero)))
                .Where(item => item.Price > 0m);
            foreach (var batch in prices.Chunk(RowsPerStatement))
            {
                await InsertAsync(connection, hour.StartsAtUtc.AddHours(1), batch, cancellationToken).ConfigureAwait(false);
            }
        }

        return missing.Count;
    }

    /// <summary>Draws the days of the items that have imported prices but no day before our own first one. Returns how many items it tried.</summary>
    public async Task<int> DrawMissingAsync(string sourceName, string gameSlug, int batchSize, DateTime deadlineUtc, CancellationToken cancellationToken)
    {
        var count = 0;
        var afterVariant = 0;
        while (timeProvider.GetUtcNow().UtcDateTime < deadlineUtc)
        {
            var variants = await historyStore.ReadVariantsWithoutGraphAsync(gameSlug, sourceName, afterVariant, batchSize, cancellationToken).ConfigureAwait(false);
            await calculator.CalculateAsync(variants, recalculates: false, cancellationToken).ConfigureAwait(false);
            count += variants.Count;
            if (variants.Count < batchSize)
            {
                break;
            }

            afterVariant = variants[^1];
        }

        return count;
    }

    private static async Task<HashSet<DateTime>> ReadFilledHoursAsync(MySqlConnection connection, int variant, DateTime fromUtc, CancellationToken cancellationToken)
    {
        await using var command = connection.CreateCommand();
        command.CommandText = FilledHoursStatement;
        command.Parameters.AddWithValue("@variant", variant);
        command.Parameters.AddWithValue("@fromUtc", fromUtc);
        var hours = new HashSet<DateTime>();
        await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
        while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
        {
            hours.Add(DateTime.SpecifyKind(reader.GetDateTime(0), DateTimeKind.Utc));
        }

        return hours;
    }

    private static async Task InsertAsync(MySqlConnection connection, DateTime bucketStartUtc, (int Variant, decimal Price)[] prices, CancellationToken cancellationToken)
    {
        await using var command = connection.CreateCommand();
        var statement = new StringBuilder("INSERT IGNORE INTO reference_price_hourly (variant_identifier, bucket_start_utc, price, marketplace_count, total_quantity) VALUES ");
        command.Parameters.AddWithValue("@bucketStartUtc", bucketStartUtc);
        for (var index = 0; index < prices.Length; index++)
        {
            statement.Append(index == 0 ? string.Empty : ", ").Append(CultureInfo.InvariantCulture, $"(@variant{index}, @bucketStartUtc, @price{index}, 1, 0)");
            command.Parameters.AddWithValue(string.Create(CultureInfo.InvariantCulture, $"@variant{index}"), prices[index].Variant);
            command.Parameters.AddWithValue(string.Create(CultureInfo.InvariantCulture, $"@price{index}"), prices[index].Price);
        }

#pragma warning disable CA2100 // Fixed SQL and generated parameter names; every value is a parameter.
        command.CommandText = statement.ToString();
#pragma warning restore CA2100
        await command.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
    }
}
