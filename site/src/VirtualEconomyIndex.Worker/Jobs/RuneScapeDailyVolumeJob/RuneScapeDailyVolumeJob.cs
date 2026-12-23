using System.Globalization;
using System.Text.Json;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Options;
using MySqlConnector;
using VirtualEconomyIndex.Domain.SourceHistory;
using VirtualEconomyIndex.Ingestion.Connectors.RuneScapeWiki;
using VirtualEconomyIndex.Ingestion.Shared;
using VirtualEconomyIndex.Worker.Jobs.RuneScape;
using VirtualEconomyIndex.Worker.Scheduling;

namespace VirtualEconomyIndex.Worker.Jobs.RuneScapeDailyVolumeJob;

/// <summary>
/// Keeps the average price and the trades of a day of the most traded items of a RuneScape game in <c>source_price_daily</c>, with
/// one request a day. The published history is imported once per item; these rows carry its volumes on, and the monthly
/// rebalance of the index of the game selects by them. The source names the day, which is up to two days ago. They have a source
/// name of their own, which the backcast does not read: the daily closes of the site come from the prices themselves.
/// </summary>
public sealed class RuneScapeDailyVolumeJob(
    string gameName,
    MySqlDataSource dataSource,
    IRuneScapeWikiItemClient itemClient,
    IConfiguration configuration,
    IOptionsMonitor<ConnectorOptions> connectorOptions,
    IOptionsMonitor<RuneScapeDailyVolumeJobOptions> options,
    TimeProvider timeProvider) : IBackgroundJob
{
    private const string Statement = """
        INSERT INTO source_price_daily (variant_identifier, source_name, price_date, price_kind, price_amount, currency_code, volume, imported_at_utc)
        SELECT mapping.variant_identifier, @sourceName, @day, 'AverageSale', trade.average_price, @currencyCode, trade.volume, @nowUtc
        FROM JSON_TABLE(@trades, '$[*]' COLUMNS (
            item_identifier VARCHAR(20) PATH '$.ItemIdentifier', average_price DECIMAL(18,4) PATH '$.AveragePrice', volume INT PATH '$.Volume')) AS trade
        JOIN marketplaces AS marketplace ON marketplace.slug = @marketplaceSlug
        JOIN marketplace_variant_mappings AS mapping ON mapping.marketplace_identifier = marketplace.identifier
            AND mapping.external_item_identifier = trade.item_identifier
        JOIN item_variants AS variant ON variant.identifier = mapping.variant_identifier
        JOIN items AS item ON item.identifier = variant.item_identifier
        ORDER BY item.name MEMBER OF(CAST(@listedNames AS JSON)) DESC, trade.average_price * trade.volume DESC, mapping.variant_identifier
        LIMIT @maximumItems
        ON DUPLICATE KEY UPDATE price_amount = VALUES(price_amount), volume = VALUES(volume), imported_at_utc = VALUES(imported_at_utc)
        """;

    public string Name => gameName + "DailyVolumeJob";

    public async Task<JobStepResult> RunStepAsync(JobStepContext context, CancellationToken cancellationToken)
    {
        var settings = options.Get(gameName);
        var nowUtc = timeProvider.GetUtcNow().UtcDateTime;
        if (!connectorOptions.Get(settings.ConnectorName).Enabled)
        {
            return JobStepResult.Completed(0, 0, "The connector is switched off.");
        }

        var daily = await itemClient.GetDailyTradesAsync(settings.ConnectorName, cancellationToken).ConfigureAwait(false);
        await using var connection = await dataSource.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        await using var command = connection.CreateCommand();
        command.CommandText = Statement;
        command.Parameters.AddWithValue("@sourceName", settings.SourceName);
        command.Parameters.AddWithValue("@day", daily.Day.ToDateTime(TimeOnly.MinValue));
        command.Parameters.AddWithValue("@currencyCode", SourcePriceDaily.GameCurrencyCode);
        command.Parameters.AddWithValue("@nowUtc", new DateTime(nowUtc.Ticks - (nowUtc.Ticks % TimeSpan.TicksPerSecond), DateTimeKind.Utc));
        command.Parameters.AddWithValue("@trades", JsonSerializer.Serialize(daily.Trades));
        command.Parameters.AddWithValue("@marketplaceSlug", settings.MarketplaceSlug);
        command.Parameters.AddWithValue("@maximumItems", settings.MaximumItems);
        command.Parameters.AddWithValue("@listedNames", ListedItemNames.ReadAsJson(configuration, settings.ListedItemsSection));
        await command.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
        return JobStepResult.Completed(1, 0, string.Create(CultureInfo.InvariantCulture, $"Trades of {daily.Day:yyyy-MM-dd} stored."));
    }
}
