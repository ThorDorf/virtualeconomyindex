using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Data.Queries.Pricing;
using VirtualEconomyIndex.Worker.Distribution.Core;
using VirtualEconomyIndex.Worker.Scheduling;

namespace VirtualEconomyIndex.Worker.Distribution.PriceNews;

/// <summary>
/// Plans one price post per run, so that the posts of a day are spread over the day: first the largest moves of every game,
/// one game after the other, then one item with its graph from every game. A game gets each of the two once a day.
/// </summary>
public sealed class PriceNewsPostJob(
    IPriceMoveReader reader,
    IPriceHistoryQuery history,
    PriceNewsWriter writer,
    IDistributionPostPlanner planner,
    IDistributionPostStore store,
    ISingleItemLog singleItemLog,
    IOptions<PriceNewsOptions> options,
    TimeProvider timeProvider) : IBackgroundJob
{
    public string Name => nameof(PriceNewsPostJob);

    public async Task<JobStepResult> RunStepAsync(JobStepContext context, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(context);
        if (!planner.HasChannel)
        {
            return JobStepResult.Completed(0, 0, "no channel is switched on");
        }

        planner.DeleteOldImages();
        var now = timeProvider.GetUtcNow().UtcDateTime;
        var planned = await store.GetKeysSinceAsync(now.Date, cancellationToken).ConfigureAwait(false);
        var games = (await reader.ReadAsync(now.AddHours(-options.Value.MaximumAgeHours), cancellationToken).ConfigureAwait(false))
            .GroupBy(move => move.GameSlug)
            .Where(game => options.Value.Games.ContainsKey(game.Key))
            .ToList();

        var content = await NextMoversAsync(games, planned, cancellationToken).ConfigureAwait(false)
            ?? await NextSingleItemAsync(games, planned, now, cancellationToken).ConfigureAwait(false);
        return content is null
            ? JobStepResult.Completed(0, 0, "nothing new to post")
            : JobStepResult.Completed(await planner.PlanAsync(content, cancellationToken).ConfigureAwait(false), 0, content.DeduplicationKey);
    }

    private async Task<DistributionPostContent?> NextMoversAsync(IEnumerable<IGrouping<string, PriceMove>> games, IReadOnlyList<string> planned, CancellationToken cancellationToken)
    {
        foreach (var game in games.Where(game => !IsPlanned(planned, PriceNewsWriter.TopMoversType, game.Key)))
        {
            var rises = game.Where(move => move.Rises).Take(options.Value.MovesPerDirection).ToList();
            var falls = game.Where(move => !move.Rises).Take(options.Value.MovesPerDirection).ToList();
            if (rises.Count == options.Value.MovesPerDirection && falls.Count == options.Value.MovesPerDirection)
            {
                return await writer.WriteTopMoversAsync(rises, falls, options.Value.Games[game.Key], cancellationToken).ConfigureAwait(false);
            }
        }

        return null;
    }

    private async Task<DistributionPostContent?> NextSingleItemAsync(IEnumerable<IGrouping<string, PriceMove>> games, IReadOnlyList<string> planned, DateTime now, CancellationToken cancellationToken)
    {
        var settings = options.Value;
        var recentPaths = await singleItemLog.GetPathsSinceAsync(now.AddDays(-settings.DaysBetweenPostsOfAnItem), cancellationToken).ConfigureAwait(false);
        foreach (var game in games.Where(game => !IsPlanned(planned, PriceNewsWriter.SingleItemType, game.Key)))
        {
            foreach (var move in game.OrderByDescending(move => Math.Abs(move.ChangePercent)).Where(move => !recentPaths.Contains(move.PagePath)))
            {
                var closes = (await history.GetAsync(move.VariantIdentifier, null, now.Date.AddDays(-settings.HistoryDays), now.Date, PriceHistoryGranularity.Daily, cancellationToken).ConfigureAwait(false))?
                    .Points.Where(point => !point.IsCarriedForward).Select(point => point.Close).ToList() ?? [];
                if (closes.Count >= settings.MinimumHistoryPoints)
                {
                    return await writer.WriteSingleItemAsync(move, closes, settings.HistoryDays, settings.Games[game.Key], cancellationToken).ConfigureAwait(false);
                }
            }
        }

        return null;
    }

    private bool IsPlanned(IReadOnlyList<string> planned, string postType, string gameSlug)
    {
        var key = writer.KeyOf(postType, gameSlug) + ":";
        return planned.Any(existing => existing.StartsWith(key, StringComparison.Ordinal));
    }
}
