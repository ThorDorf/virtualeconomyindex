using System.Globalization;
using System.Net;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Data.Context;
using VirtualEconomyIndex.Data.Writers;
using VirtualEconomyIndex.Domain.Catalogue;
using VirtualEconomyIndex.Domain.Pricing;
using VirtualEconomyIndex.Domain.SourceHistory;
using VirtualEconomyIndex.Ingestion.Connectors.PathOfExile;
using VirtualEconomyIndex.Ingestion.Shared;
using VirtualEconomyIndex.Worker.Scheduling;

namespace VirtualEconomyIndex.Worker.Jobs.PathOfExileHistoryImportJob;

/// <summary>
/// Imports the published past of the currency exchange into <c>source_price_daily</c> (decision DATA-10), from where
/// <see cref="HistoryBackcastJob.HistoryBackcastJob"/> takes it: for each day of the league the trades of one hour, all items in one
/// request. A whole day would take 24 requests. Goes from the first day of the league to yesterday, because the backcast sees
/// new history by the import time of the newest day. Then <see cref="PathOfExileGraphs"/> draws what is still missing. After a change of league it goes on with the first day of the new one.
/// </summary>
public abstract partial class PathOfExileHistoryImportJobBase(
    string connectorName,
    VirtualEconomyIndexDbContext database,
    IPathOfExileExchangeClient client,
    ISourceHistoryWriter writer,
    PathOfExileGraphs graphs,
    IOptionsMonitor<ConnectorOptions> connectorOptions,
    IOptionsMonitor<PathOfExileOptions> pathOfExileOptions,
    IOptionsMonitor<PathOfExileHistoryImportJobOptions> options,
    TimeProvider timeProvider,
    ILogger logger) : IBackgroundJob
{
    public abstract string Name { get; }

    public async Task<JobStepResult> RunStepAsync(JobStepContext context, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(context);

        var settings = options.Get(connectorName);
        if (!connectorOptions.Get(connectorName).Enabled)
        {
            return JobStepResult.Completed(0, 0, "The connector is switched off.");
        }

        var variants = await database.Set<MarketplaceVariantMapping>()
            .Where(mapping => database.Set<Marketplace>().Any(marketplace => marketplace.Identifier == mapping.MarketplaceIdentifier && marketplace.Slug == settings.MarketplaceSlug))
            .ToDictionaryAsync(mapping => mapping.ExternalItemIdentifier, mapping => mapping.VariantIdentifier, StringComparer.Ordinal, cancellationToken);
        if (variants.Count == 0)
        {
            return JobStepResult.Completed(0, 0, "The catalogue has no items yet.");
        }

        var today = DateOnly.FromDateTime(timeProvider.GetUtcNow().UtcDateTime);
        int days = 0, rowCount = 0;
        for (var day = await ReadNextDayAsync(cancellationToken);
            day < today && days < settings.DaysPerRun && timeProvider.GetUtcNow().UtcDateTime < context.DeadlineUtc;
            day = day.AddDays(1), days++)
        {
            PathOfExileHour? hour;
            try
            {
                hour = await client.GetHourAsync(connectorName, day.ToDateTime(new TimeOnly(settings.HourUtc, 0), DateTimeKind.Utc), cancellationToken);
            }
            catch (ConnectorPausedException paused)
            {
                return JobStepResult.Completed(rowCount, 1, string.Create(CultureInfo.InvariantCulture, $"{days} days, {rowCount} prices; the source is paused until {paused.ResumeAtUtc:O}."));
            }
            catch (HttpRequestException missing) when (missing.StatusCode == HttpStatusCode.NotFound)
            {
                // The source may remove old hours; the day stays empty and the next one is read.
                hour = null;
            }

            var rows = CreateRows(day, hour, variants);
            await writer.UpsertDailyAsync(rows, cancellationToken);
            rowCount += rows.Count;
            LogImported(Name, day, rows.Count);
        }

        var hourCount = await graphs.FillMissingHoursAsync(connectorName, variants, cancellationToken);
        var graphCount = await graphs.DrawMissingAsync(connectorName, connectorOptions.Get(connectorName).GameSlug!, settings.GraphsPerBatch, context.DeadlineUtc, cancellationToken);
        return JobStepResult.Completed(rowCount, 0, string.Create(CultureInfo.InvariantCulture, $"{days} days, {rowCount} prices, {hourCount} missing hours, {graphCount} items without a graph tried."));
    }

    /// <summary>The day after the newest imported one, at the earliest the first day of the league. A day without any trade is asked again only while it is the newest.</summary>
    private async Task<DateOnly> ReadNextDayAsync(CancellationToken cancellationToken)
    {
        var leagueStart = pathOfExileOptions.Get(connectorName).LeagueStartsOn!.Value;

        // Read as text: the MySQL provider cannot read a DATE column into DateOnly.
        var newest = await database.Database
            .SqlQuery<string?>($"SELECT DATE_FORMAT(MAX(price_date), '%Y-%m-%d') AS Value FROM source_price_daily WHERE source_name = {connectorName}")
            .SingleAsync(cancellationToken);
        return newest is not null && DateOnly.ParseExact(newest, "yyyy-MM-dd", CultureInfo.InvariantCulture).AddDays(1) is var next && next > leagueStart
            ? next
            : leagueStart;
    }

    private List<SourcePriceDaily> CreateRows(DateOnly day, PathOfExileHour? hour, Dictionary<string, int> variants)
    {
        var nowUtc = timeProvider.GetUtcNow().UtcDateTime;
        var importedAtUtc = new DateTime(nowUtc.Ticks - (nowUtc.Ticks % TimeSpan.TicksPerSecond), DateTimeKind.Utc);
        var rows = new List<SourcePriceDaily>();
        foreach (var (identifier, trades) in hour?.Items ?? new Dictionary<string, PathOfExileTrades>())
        {
            // Four decimals is what the column holds; an item worth less has no usable price.
            var price = Math.Round(trades.Price, 4, MidpointRounding.AwayFromZero);
            if (price > 0m && variants.TryGetValue(identifier, out var variant))
            {
                rows.Add(new SourcePriceDaily
                {
                    VariantIdentifier = variant,
                    SourceName = connectorName,
                    PriceDate = day,
                    PriceKind = SourcePriceKind.AverageSale,
                    PriceAmount = price,
                    CurrencyCode = SourcePriceDaily.GameCurrencyCode,

                    // The trades of one hour are not the volume of the day.
                    Volume = null,
                    ImportedAtUtc = importedAtUtc,
                });
            }
        }

        return rows;
    }

    [LoggerMessage(Level = LogLevel.Information, Message = "{JobName}: {Day:yyyy-MM-dd}, {PriceCount} prices stored.")]
    private partial void LogImported(string jobName, DateOnly day, int priceCount);
}
