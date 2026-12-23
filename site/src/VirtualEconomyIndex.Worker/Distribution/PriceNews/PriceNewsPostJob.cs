using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Data.Queries.Pricing;
using VirtualEconomyIndex.Worker.Distribution.Core;
using VirtualEconomyIndex.Worker.Scheduling;

namespace VirtualEconomyIndex.Worker.Distribution.PriceNews;

/// <summary>
/// Plans one price post per run, so that the posts of a day are spread over the day. The types take turns and so do the games;
/// a game gets each type a set number of times a day.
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
    private static readonly string[] Turns =
        [PriceNewsWriter.SingleItemType, PriceNewsWriter.QuestionType, PriceNewsWriter.SingleItemType, PriceNewsWriter.SwapType];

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
        var turn = planned.Select(NewsOf).Distinct(StringComparer.Ordinal).Count() % Turns.Length;
        foreach (var postType in Turns.Skip(turn).Concat(Turns.Take(turn)).Distinct())
        {
            var content = postType == PriceNewsWriter.SingleItemType
                ? await NextStoryAsync(planned, now, cancellationToken).ConfigureAwait(false)
                : await NextOfKnownItemsAsync(postType, planned, now, cancellationToken).ConfigureAwait(false);
            if (content is not null)
            {
                var number = CountOf(planned, content.DeduplicationKey) + 1;
                content = number == 1 ? content : content with { DeduplicationKey = $"{content.DeduplicationKey}-{number}" };
                return JobStepResult.Completed(await planner.PlanAsync(content, cancellationToken).ConfigureAwait(false), 0, content.DeduplicationKey);
            }
        }

        return JobStepResult.Completed(0, 0, "nothing new to post");
    }

    /// <summary>The item of the next game with the most surprising price: a large move, or an item that everyone knows.</summary>
    private async Task<DistributionPostContent?> NextStoryAsync(IReadOnlyList<string> planned, DateTime now, CancellationToken cancellationToken)
    {
        var settings = options.Value;
        var since = now.AddHours(-settings.MaximumAgeHours);
        var recentPaths = await singleItemLog.GetPathsSinceAsync(now.AddDays(-settings.DaysBetweenPostsOfAnItem), cancellationToken).ConfigureAwait(false);
        var movesByGame = (await moves.ReadAsync(since, cancellationToken).ConfigureAwait(false)).ToLookup(move => move.GameSlug);
        foreach (var (gameSlug, game) in NextGames(planned, PriceNewsWriter.SingleItemType))
        {
            (PriceMove Move, PriceStory Story, List<PriceHistoryPointReadModel> Points)? best = null;
            var known = game.KnownItems.Count == 0 ? [] : await knownItems.ReadAsync(gameSlug, game.KnownItems.Keys, since, cancellationToken).ConfigureAwait(false);
            var candidates = movesByGame[gameSlug].OrderByDescending(move => Math.Abs(move.ChangePercent)).Take(settings.CandidatesPerGame)
                .Concat(known.Select(item => new PriceMove(gameSlug, item.CurrencyCode, item.VariantIdentifier, item.Name, item.PagePath, item.Price, 0)));
            foreach (var candidate in candidates.DistinctBy(move => move.PagePath).Where(move => !recentPaths.Contains(move.PagePath)))
            {
                var points = (await history.GetAsync(candidate.VariantIdentifier, null, now.Date.AddDays(-settings.HistoryDays), now.Date, PriceHistoryGranularity.Daily, cancellationToken).ConfigureAwait(false))?
                    .Points.Where(point => !point.IsCarriedForward && point.PeriodStartUtc < now.Date).ToList() ?? [];
                if (points.Count < settings.MinimumHistoryPoints)
                {
                    continue;
                }

                var story = PriceStory.Of(candidate.Price, candidate.ChangePercent, [.. points.Select(point => point.Close)]);
                if (game.KnownItems.ContainsKey(candidate.ItemName))
                {
                    story = story with { Strength = story.Strength * settings.KnownItemWeight };
                }

                if (story.Strength >= Math.Max(settings.MinimumChangePercent, best?.Story.Strength ?? 0))
                {
                    best = (candidate, story, points);
                }
            }

            if (best is { } found)
            {
                return await writer.WriteStoryAsync(found.Move, found.Story, [.. found.Points.Select(point => point.Close)], found.Points[0].PeriodStartUtc, game, cancellationToken).ConfigureAwait(false);
            }
        }

        return null;
    }

    private async Task<DistributionPostContent?> NextOfKnownItemsAsync(string postType, IReadOnlyList<string> planned, DateTime now, CancellationToken cancellationToken)
    {
        var settings = options.Value;
        foreach (var (gameSlug, game) in NextGames(planned, postType).Where(entry => entry.Value.KnownItems.Count > 1))
        {
            var items = await knownItems.ReadAsync(gameSlug, game.KnownItems.Keys, now.AddHours(-settings.MaximumAgeHours), cancellationToken).ConfigureAwait(false);
            var isQuestion = postType == PriceNewsWriter.QuestionType;
            var pairs = isQuestion ? PairsOf(game, items, settings.MinimumQuestionRatio, settings.MaximumQuestionRatio) : PairsOf(game, items, settings.MinimumSwapRatio, PriceCardSvg.MaximumCopies + 0.99m);
            if (pairs.Count == 0)
            {
                continue;
            }

            // Another pair every time, and the dear one not always on the same side.
            var day = DateOnly.FromDateTime(now).DayNumber * settings.PostsPerTypeAndGamePerDay + CountOf(planned, postType, gameSlug);
            var (dear, cheap) = pairs[(int)(day * 7919L % pairs.Count)];
            var content = isQuestion
                ? await (day % 2 == 0 ? writer.WriteQuestionAsync(dear, cheap, game, cancellationToken) : writer.WriteQuestionAsync(cheap, dear, game, cancellationToken)).ConfigureAwait(false)
                : await writer.WriteSwapAsync(dear, cheap, (int)(dear.Price / cheap.Price), game, cancellationToken).ConfigureAwait(false);
            if (content is not null)
            {
                return content;
            }
        }

        return null;
    }

    private static List<(KnownItem Dear, KnownItem Cheap)> PairsOf(PriceNewsGameOptions game, IReadOnlyList<KnownItem> items, decimal minimumRatio, decimal maximumRatio)
    {
        List<(KnownItem Dear, KnownItem Cheap)> pairs =
            [.. from dear in items
                from cheap in items
                where dear.Price >= cheap.Price * minimumRatio && dear.Price <= cheap.Price * maximumRatio && dear.PagePath != cheap.PagePath
                select (dear, cheap)];
        var unlike = pairs.Where(pair => KindOf(game, pair.Dear) != KindOf(game, pair.Cheap)).ToList();
        return unlike.Count > 0 ? unlike : pairs;
    }

    /// <summary>The drawing without its colour. Two swords side by side make a dull picture, so they are paired only when a game has nothing else, such as cases.</summary>
    private static string KindOf(PriceNewsGameOptions game, KnownItem item) => game.KnownItems.GetValueOrDefault(item.Name, item.Name).Split('-')[0];

    /// <summary>The games that may still get a post of this type today; those with the fewest come first.</summary>
    private IEnumerable<KeyValuePair<string, PriceNewsGameOptions>> NextGames(IReadOnlyList<string> planned, string postType) =>
        options.Value.Games
            .Where(entry => CountOf(planned, postType, entry.Key) < options.Value.PostsPerTypeAndGamePerDay)
            .OrderBy(entry => CountOf(planned, postType, entry.Key))
            .ThenBy(entry => entry.Key, StringComparer.Ordinal);

    private int CountOf(IReadOnlyList<string> planned, string postType, string gameSlug) => CountOf(planned, writer.KeyOf(postType, gameSlug));

    /// <summary>The second post of a day has the key of the first with a number behind it.</summary>
    private static int CountOf(IReadOnlyList<string> planned, string key) =>
        planned.Select(NewsOf).Distinct(StringComparer.Ordinal).Count(news => news == key || news.StartsWith(key + "-", StringComparison.Ordinal));

    /// <summary>The key without the channel and the language.</summary>
    private static string NewsOf(string key) => string.Join(':', key.Split(':').Take(3));
}
