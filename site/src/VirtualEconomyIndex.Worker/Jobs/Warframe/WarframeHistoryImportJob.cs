using System.Globalization;
using Microsoft.Extensions.Options;
using MySqlConnector;
using VirtualEconomyIndex.Data.Writers;
using VirtualEconomyIndex.Domain.SourceHistory;
using VirtualEconomyIndex.Ingestion.Connectors.WarframeMarket;
using VirtualEconomyIndex.Ingestion.Shared;
using VirtualEconomyIndex.Worker.Scheduling;

namespace VirtualEconomyIndex.Worker.Jobs.Warframe;

/// <summary>
/// Imports a year of daily prices and trades of Warframe, one request per day for all items together, and after that the days that
/// are missing (decision DATA-10). It walks from the oldest day to the newest, so the newest stored day says how far it has come.
/// When items have joined the catalogue it reads the last weeks again for them.
/// </summary>
public sealed class WarframeHistoryImportJob(
    WarframeMarketClient client,
    MySqlDataSource dataSource,
    ISourceHistoryWriter writer,
    IOptionsMonitor<ConnectorOptions> connectorOptions,
    IOptions<WarframeJobsOptions> options,
    TimeProvider timeProvider) : IBackgroundJob
{
    private const string DayFormat = "yyyy-MM-dd";

    private const string VariantsStatement = """
        SELECT variant.identifier, item.name, mapping.external_item_identifier, variant.created_at_utc,
            (SELECT MAX(daily.price_date) FROM source_price_daily AS daily
                WHERE daily.variant_identifier = variant.identifier AND daily.source_name IN (@sourceName, @laterDaysSourceName))
        FROM marketplace_variant_mappings AS mapping
        JOIN marketplaces AS marketplace ON marketplace.identifier = mapping.marketplace_identifier AND marketplace.slug = @marketplaceSlug
        JOIN item_variants AS variant ON variant.identifier = mapping.variant_identifier
        JOIN items AS item ON item.identifier = variant.item_identifier
        """;

    public string Name => nameof(WarframeHistoryImportJob);

    public async Task<JobStepResult> RunStepAsync(JobStepContext context, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(context);
        var settings = options.Value;
        if (!connectorOptions.Get(WarframeMarketClient.HistoryClientName).Enabled)
        {
            return JobStepResult.Completed(0, 0, "The source is switched off.");
        }

        var variants = await ReadVariantsAsync(settings, cancellationToken);
        if (variants.Count == 0)
        {
            throw new InvalidOperationException($"The exchange {settings.MarketplaceSlug} has no items yet; the next call tries again.");
        }

        var startedAtUtc = timeProvider.GetUtcNow().UtcDateTime;
        var stopAtUtc = startedAtUtc.AddSeconds(settings.SecondsPerStep);

        // The current day is not finished, so its figures would still change.
        var lastDay = DateOnly.FromDateTime(startedAtUtc).AddDays(-1);
        var day = DateOnly.TryParseExact(context.SavedState, DayFormat, CultureInfo.InvariantCulture, DateTimeStyles.None, out var saved)
            ? saved
            : GetFirstDay(settings, variants, lastDay);
        var byName = variants.ToDictionary(variant => variant.Key, StringComparer.Ordinal);
        int stored = 0, missing = 0;
        while (day <= lastDay)
        {
            if (await client.GetDailyTradesAsync(day, cancellationToken) is { } trades)
            {
                stored += await StoreAsync(settings, byName, trades, day, startedAtUtc, cancellationToken);
            }
            else
            {
                missing++;
            }

            day = day.AddDays(1);
            if (day <= lastDay && timeProvider.GetUtcNow().UtcDateTime >= stopAtUtc)
            {
                return JobStepResult.Continue(
                    day.ToString(DayFormat, CultureInfo.InvariantCulture), stored, missing, lastDay.DayNumber - day.DayNumber + 1, Summarise(stored, missing));
            }
        }

        return JobStepResult.Completed(stored, missing, Summarise(stored, missing));
    }

    private static DateOnly GetFirstDay(WarframeJobsOptions settings, IReadOnlyList<Variant> variants, DateOnly lastDay)
    {
        var oldest = lastDay.AddDays(1 - settings.MaximumDays);
        if (variants.Max(variant => variant.NewestDay) is not { } newest || newest < oldest)
        {
            return oldest;
        }

        var missing = newest.AddDays(1);
        var forNewItems = lastDay.AddDays(1 - settings.DaysForNewItems);
        return variants.Any(variant => variant.NewestDay is null && variant.CreatedDay > newest) && forNewItems < missing ? forNewItems : missing;
    }

    private async Task<int> StoreAsync(
        WarframeJobsOptions settings,
        Dictionary<string, Variant> variants,
        IReadOnlyList<WarframeDailyTrade> trades,
        DateOnly day,
        DateTime nowUtc,
        CancellationToken cancellationToken)
    {
        var importedAtUtc = new DateTime(nowUtc.Ticks - (nowUtc.Ticks % TimeSpan.TicksPerSecond), DateTimeKind.Utc);
        var rows = new List<SourcePriceDaily>();
        foreach (var trade in trades.DistinctBy(trade => (trade.Name, trade.Rank)))
        {
            if (!variants.TryGetValue(WarframeMarketConnector.GetIdentifier(trade.Name, trade.Rank), out var variant))
            {
                continue;
            }

            rows.Add(new SourcePriceDaily
            {
                VariantIdentifier = variant.Identifier,
                SourceName = day < variant.CreatedDay ? settings.SourceName : settings.LaterDaysSourceName,
                PriceDate = day,
                PriceKind = SourcePriceKind.AverageSale,
                PriceAmount = trade.AveragePrice,
                CurrencyCode = SourcePriceDaily.GameCurrencyCode,
                Volume = trade.Volume,
                ImportedAtUtc = importedAtUtc,
            });
        }

        await writer.UpsertDailyAsync(rows, cancellationToken);
        return rows.Count;
    }

    private async Task<List<Variant>> ReadVariantsAsync(WarframeJobsOptions settings, CancellationToken cancellationToken)
    {
        await using var connection = await dataSource.OpenConnectionAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText = VariantsStatement;
        command.Parameters.AddWithValue("@sourceName", settings.SourceName);
        command.Parameters.AddWithValue("@laterDaysSourceName", settings.LaterDaysSourceName);
        command.Parameters.AddWithValue("@marketplaceSlug", settings.MarketplaceSlug);
        var variants = new List<Variant>();
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        while (await reader.ReadAsync(cancellationToken))
        {
            var identifier = reader.GetString(2);
            var rankStart = identifier.IndexOf(':', StringComparison.Ordinal);
            variants.Add(new Variant(
                reader.GetInt32(0),
                reader.GetString(1) + (rankStart < 0 ? string.Empty : identifier[rankStart..]),
                DateOnly.FromDateTime(reader.GetDateTime(3)),
                await reader.IsDBNullAsync(4, cancellationToken) ? null : DateOnly.FromDateTime(reader.GetDateTime(4))));
        }

        return [.. variants.DistinctBy(variant => variant.Key, StringComparer.Ordinal)];
    }

    private static string Summarise(int stored, int missing) =>
        string.Create(CultureInfo.InvariantCulture, $"{stored} daily prices stored, {missing} days not published.");

    /// <summary>A priced version. Its key is the name of the item, with the rank as in the identifier: relics.run knows items by name only.</summary>
    private sealed record Variant(int Identifier, string Key, DateOnly CreatedDay, DateOnly? NewestDay);
}
