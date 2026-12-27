using System.Globalization;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Polly;
using VirtualEconomyIndex.Data.Context;
using VirtualEconomyIndex.Domain.Catalogue;
using VirtualEconomyIndex.Ingestion.Connectors.RuneScapeWiki;
using VirtualEconomyIndex.Ingestion.Shared;
using VirtualEconomyIndex.Worker.Scheduling;

namespace VirtualEconomyIndex.Web.Pages.PriceHistory.Collecting;

/// <summary>
/// Collects the weekly prices of the items on the price history pages: the whole history of a few items per run, those without one
/// first, and the prices of now of all items a few times a day.
/// </summary>
public sealed class PriceHistoryJob(
    VirtualEconomyIndexDbContext database,
    CollectedPricesStore store,
    IRuneScapeWikiItemClient client,
    IOptions<PriceHistoryOptions> options,
    TimeProvider timeProvider) : IBackgroundJob
{
    public string Name => nameof(PriceHistoryJob);

    public async Task<JobStepResult> RunStepAsync(JobStepContext context, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(context);

        var results = new List<string>();
        foreach (var (gameSlug, settings) in options.Value.Games)
        {
            results.Add(gameSlug + ": " + await CollectAsync(gameSlug, settings, context.DeadlineUtc, cancellationToken));
        }

        return JobStepResult.Completed(results.Count, 0, string.Join(" ", results));
    }

    private async Task<string> CollectAsync(string gameSlug, PriceHistoryGameOptions settings, DateTime deadlineUtc, CancellationToken cancellationToken)
    {
        var identifiers = await ReadIdentifiersAsync(gameSlug, settings, cancellationToken);
        var kept = await store.ReadAsync(settings.ConnectorName, cancellationToken);
        var items = kept.Items.Where(item => identifiers.ContainsKey(item.Key)).ToDictionary(StringComparer.Ordinal);
        var latestAtUtc = kept.LatestAtUtc;
        var today = DateOnly.FromDateTime(timeProvider.GetUtcNow().UtcDateTime);
        var collected = 0;
        string? failure = null;
        try
        {
            if (items.Count > 0 && timeProvider.GetUtcNow().UtcDateTime - latestAtUtc >= TimeSpan.FromHours(settings.LatestIntervalHours))
            {
                foreach (var names in items.Keys.Chunk(settings.LatestPerRequest))
                {
                    var prices = await client.GetLatestGuidePricesAsync(settings.ConnectorName, [.. names.Select(name => identifiers[name])], cancellationToken);
                    foreach (var name in names.Where(name => prices.ContainsKey(identifiers[name])))
                    {
                        items[name] = items[name].WithLatest(PriceWeek.Of(today), prices[identifiers[name]]);
                    }
                }

                latestAtUtc = timeProvider.GetUtcNow().UtcDateTime;
            }

            var due = identifiers.Keys
                .Where(name => !items.TryGetValue(name, out var item) || item.CollectedOn.AddDays(settings.RefreshDays) <= today)
                .OrderBy(name => items.TryGetValue(name, out var item) ? item.CollectedOn : DateOnly.MinValue)
                // The pages count in bonds: without its history none of them can be shown.
                .ThenBy(name => name != settings.BondName)
                .Take(settings.ItemsPerRun);
            foreach (var name in due)
            {
                if (timeProvider.GetUtcNow().UtcDateTime >= deadlineUtc)
                {
                    break;
                }

                var days = await client.GetGuideHistoryAsync(settings.ConnectorName, identifiers[name], cancellationToken);

                // An item without a usable history is kept as empty, so that it is not requested in every run.
                items[name] = WeeklyPrices.From(days, settings, today) ?? new CollectedPrices(PriceWeek.Of(today), [], [], today);
                collected++;
                await Task.Delay(TimeSpan.FromSeconds(options.Value.RequestSecondsBetweenItems), timeProvider, cancellationToken);
            }
        }
        catch (Exception exception) when (exception is HttpRequestException or ExecutionRejectedException or JsonException or ConnectorPausedException)
        {
            // What was collected is kept; the next run goes on.
            failure = " The source gave no usable answer: " + exception.Message;
        }

        if (collected > 0 || latestAtUtc != kept.LatestAtUtc)
        {
            await store.WriteAsync(settings.ConnectorName, new CollectedGame(latestAtUtc, items), cancellationToken);
        }

        return string.Create(CultureInfo.InvariantCulture, $"{collected} histories collected, {items.Count} of {identifiers.Count} kept.{failure}");
    }

    /// <summary>The identifiers of the source by item name.</summary>
    private async Task<Dictionary<string, int>> ReadIdentifiersAsync(string gameSlug, PriceHistoryGameOptions settings, CancellationToken cancellationToken)
    {
        var names = settings.ItemNames.ToList();
        var rows = await database.Set<Item>()
            .AsNoTracking()
            .Where(item => database.Set<Game>().Any(game => game.Identifier == item.GameIdentifier && game.Slug == gameSlug) && names.Contains(item.Name))
            .Select(item => new { item.Name, item.SourceKey })
            .ToListAsync(cancellationToken);
        return rows
            .Where(row => int.TryParse(row.SourceKey, NumberStyles.None, CultureInfo.InvariantCulture, out _))
            .GroupBy(row => row.Name, StringComparer.Ordinal)
            .ToDictionary(group => group.Key, group => int.Parse(group.First().SourceKey, CultureInfo.InvariantCulture), StringComparer.Ordinal);
    }
}
