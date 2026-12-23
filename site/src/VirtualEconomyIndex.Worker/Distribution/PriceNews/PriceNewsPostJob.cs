using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Data.Queries.Pricing;
using VirtualEconomyIndex.Worker.Distribution.Core;
using VirtualEconomyIndex.Worker.Scheduling;

namespace VirtualEconomyIndex.Worker.Distribution.PriceNews;

/// <summary>
/// Plans one price post per run, so that the posts of a day are spread over the day. The games take turns.
/// </summary>
public sealed class PriceNewsPostJob(
    IPriceMoveReader moves,
    IKnownItemReader knownItems,
    IPriceHistoryQuery history,
    PriceNewsWriter writer,
    IDistributionPostPlanner planner,
    IDistributionPostStore store,
    ISingleItemLog singleItemLog,
    IOptions<PriceNewsOptions> options,
    TimeProvider timeProvider) : IBackgroundJob
{
    private const int PictureAttempts = 3;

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
        if (await NextStoryAsync(planned, now, cancellationToken).ConfigureAwait(false) is not { } content)
        {
            return JobStepResult.Completed(0, 0, "nothing new to post");
        }

        var number = CountOf(planned, content.DeduplicationKey) + 1;
        content = number == 1 ? content : content with { DeduplicationKey = $"{content.DeduplicationKey}-{number}" };
        return JobStepResult.Completed(await planner.PlanAsync(content, cancellationToken).ConfigureAwait(false), 0, content.DeduplicationKey);
    }

    /// <summary>The item of the next game with the most surprising price: a large move, or an item that everyone knows.</summary>
    private async Task<DistributionPostContent?> NextStoryAsync(IReadOnlyList<string> planned, DateTime now, CancellationToken cancellationToken)
    {
        var settings = options.Value;
        var since = now.AddHours(-settings.MaximumAgeHours);
        var recentPaths = await singleItemLog.GetPathsSinceAsync(now.AddDays(-settings.DaysBetweenPostsOfAnItem), cancellationToken).ConfigureAwait(false);
        var movesByGame = (await moves.ReadAsync(since, cancellationToken).ConfigureAwait(false)).ToLookup(move => move.GameSlug);
        foreach (var (gameSlug, game) in NextGames(planned))
        {
            List<(PriceMove Move, PriceStory Story, List<PriceHistoryPointReadModel> Points)> stories = [];
            var known = game.KnownItems.Count == 0 ? [] : await knownItems.ReadAsync(gameSlug, game.KnownItems, since, cancellationToken).ConfigureAwait(false);
            var candidates = movesByGame[gameSlug].OrderByDescending(move => Math.Abs(move.ChangePercent)).Take(settings.CandidatesPerGame)
                .Concat(known.Select(item => new PriceMove(gameSlug, item.CurrencyCode, item.VariantIdentifier, item.Name, item.PagePath, item.Price, 0, item.ImageSourceUrl)));
            foreach (var candidate in candidates.DistinctBy(move => move.PagePath).Where(move => !recentPaths.Contains(move.PagePath)))
            {
                var points = (await history.GetAsync(candidate.VariantIdentifier, null, now.Date.AddDays(-settings.HistoryDays), now.Date, PriceHistoryGranularity.Daily, cancellationToken).ConfigureAwait(false))?
                    .Points.Where(point => !point.IsCarriedForward && point.PeriodStartUtc < now.Date).ToList() ?? [];
                if (points.Count < settings.MinimumHistoryPoints)
                {
                    continue;
                }

                var weekIndex = points.FindIndex(point => point.PeriodStartUtc == now.Date.AddDays(-7));
                if (PriceStory.Of(candidate.Price, [.. points.Select(point => point.Close)], weekIndex) is not { } story)
                {
                    continue;
                }

                if (game.KnownItems.Contains(candidate.ItemName, StringComparer.OrdinalIgnoreCase))
                {
                    story = story with { Strength = story.Strength * settings.KnownItemWeight };
                }

                if (Math.Abs(story.ChangePercent) >= settings.MinimumChangePercent && story.ChangePercent <= settings.MaximumStoryChangePercent)
                {
                    stories.Add((candidate, story, points));
                }
            }

            // An item whose picture is missing makes room for the next one.
            foreach (var found in stories.OrderByDescending(found => found.Story.Strength).Take(PictureAttempts))
            {
                var points = found.Points[found.Story.StartIndex..];
                var content = await writer.WriteAsync(found.Move, found.Story, [.. points.Select(point => point.Close)], points[0].PeriodStartUtc, game, cancellationToken).ConfigureAwait(false);
                if (content is not null)
                {
                    return content;
                }
            }
        }

        return null;
    }

    /// <summary>The games that may still get a post today; those with the fewest come first.</summary>
    private IEnumerable<KeyValuePair<string, PriceNewsGameOptions>> NextGames(IReadOnlyList<string> planned) =>
        options.Value.Games
            .Where(entry => CountOf(planned, writer.KeyOf(entry.Key)) < options.Value.PostsPerGamePerDay)
            .OrderBy(entry => CountOf(planned, writer.KeyOf(entry.Key)))
            .ThenBy(entry => entry.Key, StringComparer.Ordinal);

    /// <summary>The second post of a day has the key of the first with a number behind it.</summary>
    private static int CountOf(IReadOnlyList<string> planned, string key) =>
        planned.Select(NewsOf).Distinct(StringComparer.Ordinal).Count(news => news == key || news.StartsWith(key + "-", StringComparison.Ordinal));

    /// <summary>The key without the channel and the language.</summary>
    private static string NewsOf(string key) => string.Join(':', key.Split(':').Take(3));
}
