using System.Globalization;
using System.Text.Json;
using Microsoft.Extensions.Logging;
using MySqlConnector;
using Polly;
using VirtualEconomyIndex.Data.Writers;
using VirtualEconomyIndex.Domain.SourceHistory;
using VirtualEconomyIndex.Ingestion.History.Contract;
using VirtualEconomyIndex.Ingestion.Shared;
using VirtualEconomyIndex.Worker.Scheduling;

namespace VirtualEconomyIndex.Worker.DailySeriesImport;

/// <summary>Reads the daily series of some items from <paramref name="firstDay"/> on, by the identifier at the exchange. An item without days may be missing.</summary>
public delegate Task<IReadOnlyDictionary<string, IReadOnlyList<SourceDailyPoint>>> ReadDailySeries(
    IReadOnlyList<string> externalItemIdentifiers,
    DateOnly firstDay,
    CancellationToken cancellationToken);

/// <summary>
/// Imports the daily prices and volumes an exchange of a game publishes into <c>source_price_daily</c> (decision DATA-10). One run
/// starts with the configured best-known items and walks over every item once, a few per request. It asks only for the days that
/// are missing: the whole history at first, then
/// the last days. The position is the saved state, so a run takes as many steps as it needs. A request that fails is passed
/// until the next run; a paused source fails the step, and the run goes on from the same position later.
/// </summary>
public sealed partial class DailySeriesImporter(
    MySqlDataSource dataSource,
    ISourceHistoryWriter writer,
    TimeProvider timeProvider,
    ILogger<DailySeriesImporter> logger)
{
    private const string ItemsStatement = """
        SELECT mapping.variant_identifier, MIN(mapping.external_item_identifier),
            (SELECT MAX(daily.price_date) FROM source_price_daily AS daily
                WHERE daily.variant_identifier = mapping.variant_identifier AND daily.source_name IN (@sourceName, @laterDaysSourceName))
        FROM marketplace_variant_mappings AS mapping
        JOIN marketplaces AS marketplace ON marketplace.identifier = mapping.marketplace_identifier AND marketplace.slug = @marketplaceSlug
        WHERE mapping.variant_identifier > @afterVariantIdentifier
            AND (@onlyItemIdentifiers = '' OR FIND_IN_SET(mapping.external_item_identifier, @onlyItemIdentifiers) > 0)
        GROUP BY mapping.variant_identifier
        ORDER BY mapping.variant_identifier
        LIMIT @itemCount
        """;

    public async Task<JobStepResult> RunStepAsync(DailySeriesImportOptions options, ReadDailySeries readSeries, JobStepContext context, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(options);
        ArgumentNullException.ThrowIfNull(readSeries);
        ArgumentNullException.ThrowIfNull(context);

        var startedAtUtc = timeProvider.GetUtcNow().UtcDateTime;
        var stopAtUtc = startedAtUtc.AddSeconds(options.SecondsPerStep);
        stopAtUtc = stopAtUtc < context.DeadlineUtc ? stopAtUtc : context.DeadlineUtc;

        // The current day is not finished, so its figures would still change.
        var lastDay = DateOnly.FromDateTime(startedAtUtc).AddDays(-1);
        var position = int.TryParse(context.SavedState, NumberStyles.None, CultureInfo.InvariantCulture, out var saved) ? saved : 0;
        int items = 0, days = 0, failed = 0;

        // The walk after them skips these items, so that one without any day is not asked for twice in a run.
        var firstItems = position == 0 && options.FirstItemIdentifiers.Count > 0
            ? await ReadItemsAsync(options, position, options.FirstItemIdentifiers.Count, options.FirstItemIdentifiers, cancellationToken).ConfigureAwait(false)
            : [];
        foreach (var batch in firstItems.Chunk(options.ItemsPerRequest))
        {
            if (await ImportBatchAsync(batch).ConfigureAwait(false) is { } stopped)
            {
                return stopped;
            }
        }

        do
        {
            var batch = await ReadItemsAsync(options, position, options.ItemsPerRequest, [], cancellationToken).ConfigureAwait(false);
            if (batch.Count == 0)
            {
                if (position == 0)
                {
                    throw new InvalidOperationException($"The exchange {options.MarketplaceSlug} has no items yet; the next call tries again.");
                }

                return JobStepResult.Completed(items, failed, Summarise(items, days, failed));
            }

            if (await ImportBatchAsync([.. batch.Where(item => !options.FirstItemIdentifiers.Contains(item.ExternalItemIdentifier))]).ConfigureAwait(false) is { } stopped)
            {
                return stopped;
            }

            position = batch[^1].VariantIdentifier;
        }
        while (timeProvider.GetUtcNow().UtcDateTime < stopAtUtc);

        return JobStepResult.Continue(position.ToString(CultureInfo.InvariantCulture), items, failed, null, Summarise(items, days, failed));

        // Returns the result of the step when the source is paused.
        async Task<JobStepResult?> ImportBatchAsync(IReadOnlyList<SeriesItem> batch)
        {
            var missing = batch.Where(item => item.NewestDay is null || item.NewestDay < lastDay).ToList();

            // Items without any day are asked for on their own. Otherwise one that is never traded makes the source send the whole history of the others every day.
            foreach (var group in missing.GroupBy(item => item.NewestDay is null).Select(group => group.ToList()))
            {
                try
                {
                    days += await ImportAsync(options, readSeries, group, lastDay, startedAtUtc, cancellationToken).ConfigureAwait(false);
                    items += group.Count;
                }
                catch (ConnectorPausedException paused)
                {
                    return JobStepResult.Completed(items, failed + 1, string.Create(CultureInfo.InvariantCulture, $"The source is paused until {paused.ResumeAtUtc:O}."));
                }
                catch (Exception exception) when (exception is HttpRequestException or ExecutionRejectedException or JsonException)
                {
                    failed += group.Count;
                    LogFailed(exception, options.SourceName, group[0].ExternalItemIdentifier);
                }
            }

            return null;
        }
    }

    private async Task<int> ImportAsync(
        DailySeriesImportOptions options,
        ReadDailySeries readSeries,
        IReadOnlyList<SeriesItem> items,
        DateOnly lastDay,
        DateTime nowUtc,
        CancellationToken cancellationToken)
    {
        var oldestDay = lastDay.AddDays(1 - options.MaximumDays);
        var oldestLaterDay = lastDay.AddDays(1 - options.MaximumLaterDays);
        DateOnly FirstDay(SeriesItem item) => item.NewestDay is not { } newest ? oldestDay : newest >= oldestLaterDay ? newest.AddDays(1 - options.RereadDays) : oldestLaterDay;

        var series = await readSeries([.. items.Select(item => item.ExternalItemIdentifier)], items.Min(FirstDay), cancellationToken).ConfigureAwait(false);
        var importedAtUtc = new DateTime(nowUtc.Ticks - (nowUtc.Ticks % TimeSpan.TicksPerSecond), DateTimeKind.Utc);
        var rows = new List<SourcePriceDaily>();
        foreach (var item in items)
        {
            rows.AddRange(series.GetValueOrDefault(item.ExternalItemIdentifier, [])
                .Where(point => point.Date >= FirstDay(item) && point.Date <= lastDay)
                .DistinctBy(point => point.Date)
                .Select(point => new SourcePriceDaily
                {
                    VariantIdentifier = item.VariantIdentifier,
                    SourceName = item.NewestDay is null ? options.SourceName : options.LaterDaysSourceName,
                    PriceDate = point.Date,
                    PriceKind = Enum.Parse<SourcePriceKind>(point.PriceKind),
                    PriceAmount = point.Price,
                    CurrencyCode = SourcePriceDaily.GameCurrencyCode,
                    Volume = point.Volume,
                    ImportedAtUtc = importedAtUtc,
                }));
        }

        await writer.UpsertDailyAsync(rows, cancellationToken).ConfigureAwait(false);
        return rows.Count;
    }

    private async Task<List<SeriesItem>> ReadItemsAsync(
        DailySeriesImportOptions options, int afterVariantIdentifier, int itemCount, IReadOnlyList<string> onlyItemIdentifiers, CancellationToken cancellationToken)
    {
        await using var connection = await dataSource.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        await using var command = connection.CreateCommand();
        command.CommandText = ItemsStatement;
        command.Parameters.AddWithValue("@sourceName", options.SourceName);
        command.Parameters.AddWithValue("@laterDaysSourceName", options.LaterDaysSourceName);
        command.Parameters.AddWithValue("@marketplaceSlug", options.MarketplaceSlug);
        command.Parameters.AddWithValue("@afterVariantIdentifier", afterVariantIdentifier);
        command.Parameters.AddWithValue("@onlyItemIdentifiers", string.Join(',', onlyItemIdentifiers));
        command.Parameters.AddWithValue("@itemCount", itemCount);
        var items = new List<SeriesItem>();
        await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
        while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
        {
            items.Add(new SeriesItem(
                reader.GetInt32(0),
                reader.GetString(1),
                await reader.IsDBNullAsync(2, cancellationToken).ConfigureAwait(false) ? null : DateOnly.FromDateTime(reader.GetDateTime(2))));
        }

        return items;
    }

    private static string Summarise(int items, int days, int failed) =>
        string.Create(CultureInfo.InvariantCulture, $"{items} items asked for, {days} days stored, {failed} items without a usable answer.");

    [LoggerMessage(Level = LogLevel.Warning, Message = "Daily series {SourceName}: no usable answer for the request that starts with item {ExternalItemIdentifier}.")]
    private partial void LogFailed(Exception exception, string sourceName, string externalItemIdentifier);

    private sealed record SeriesItem(int VariantIdentifier, string ExternalItemIdentifier, DateOnly? NewestDay);
}
