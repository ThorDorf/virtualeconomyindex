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

namespace VirtualEconomyIndex.Web.Pages.ItemPriceLists.Spells;

/// <summary>Requests the daily guide prices of the runes a few times a day and keeps their monthly averages: one request per rune.</summary>
public sealed class SpellRunePriceJob(
    VirtualEconomyIndexDbContext database,
    RuneMonthsStore store,
    IRuneScapeWikiItemClient client,
    IOptions<SpellCostOptions> options,
    TimeProvider timeProvider) : IBackgroundJob
{
    public string Name => nameof(SpellRunePriceJob);

    public async Task<JobStepResult> RunStepAsync(JobStepContext context, CancellationToken cancellationToken)
    {
        var settings = options.Value;
        var now = timeProvider.GetUtcNow().UtcDateTime;
        if (await store.ReadAsync(cancellationToken) is { } kept
            && now - kept.CollectedAtUtc < TimeSpan.FromHours(settings.RefreshHours)
            && settings.RuneNames.All(kept.Months.ContainsKey))
        {
            return JobStepResult.Completed(0, 0, "The prices are recent.");
        }

        var names = settings.RuneNames.ToList();
        var runes = await database.Set<Item>()
            .AsNoTracking()
            .Where(item => database.Set<Game>().Any(game => game.Identifier == item.GameIdentifier && game.Slug == settings.GameSlug) && names.Contains(item.Name))
            .Select(item => new { item.Name, item.SourceKey })
            .ToListAsync(cancellationToken);
        var months = new Dictionary<string, IReadOnlyDictionary<DateOnly, decimal>>(StringComparer.Ordinal);
        try
        {
            foreach (var rune in runes)
            {
                var days = await client.GetGuideHistoryAsync(settings.ConnectorName, int.Parse(rune.SourceKey, CultureInfo.InvariantCulture), cancellationToken);
                months[rune.Name] = SpellCostCalculator.MonthsOf(days, settings.FirstMonth);
            }
        }
        catch (Exception exception) when (exception is HttpRequestException or ExecutionRejectedException or JsonException or ConnectorPausedException)
        {
            // All runes are kept from one time or none: half new prices would make a wrong sum.
            return JobStepResult.Completed(0, 0, "The source gave no usable answer: " + exception.Message);
        }

        if (names.Any(name => !months.TryGetValue(name, out var prices) || prices.Count == 0))
        {
            return JobStepResult.Completed(0, 0, "A rune has no prices; the kept ones stay.");
        }

        await store.WriteAsync(new RuneMonths(now, months), cancellationToken);
        return JobStepResult.Completed(months.Count, 0, "Collected.");
    }
}
