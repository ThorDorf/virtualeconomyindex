using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Worker.Distribution.Core;
using VirtualEconomyIndex.Worker.Scheduling;

namespace VirtualEconomyIndex.Worker.Distribution.PriceNews;

/// <summary>
/// Plans the first idea of the list that is true now and was not posted lately; spread over the day. An idea of another form and
/// another game than the last post goes first, so that no two posts in a row look alike.
/// </summary>
public sealed class PriceNewsPostJob(
    PriceIdeaWriter writer,
    IDistributionPostPlanner planner,
    IDistributionPostStore store,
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
        if (IdeasOf(await store.GetKeysSinceAsync(now.Date, cancellationToken).ConfigureAwait(false)).Count >= options.Value.PostsPerDay)
        {
            return JobStepResult.Completed(0, 0, "enough for today");
        }

        if (now.Hour < options.Value.FirstHourUtc
            || IdeasOf(await store.GetKeysSinceAsync(now.AddMinutes(-options.Value.MinutesBetweenPosts), cancellationToken).ConfigureAwait(false)).Count > 0)
        {
            return JobStepResult.Completed(0, 0, "not time for the next one yet");
        }

        var keys = await store.GetKeysSinceAsync(now.AddDays(-options.Value.DaysBetweenRepeats), cancellationToken).ConfigureAwait(false);
        var recent = IdeasOf(keys);
        var last = options.Value.Ideas.LastOrDefault(idea => keys.Count > 0 && IdeasOf([keys[^1]]).Contains(PriceIdeaWriter.KeyOf(idea)));
        foreach (var idea in options.Value.Ideas
            .Where(idea => (idea.Until ?? DateOnly.MaxValue) >= DateOnly.FromDateTime(now) && !recent.Contains(PriceIdeaWriter.KeyOf(idea)))
            .OrderBy(idea => LikenessOf(idea, last)))
        {
            if (await writer.WriteAsync(idea, cancellationToken).ConfigureAwait(false) is { } content)
            {
                // The day keeps the key unique when the idea comes back.
                content = content with { DeduplicationKey = $"{content.DeduplicationKey}:{now:yyyy-MM-dd}" };
                return JobStepResult.Completed(await planner.PlanAsync(content, cancellationToken).ConfigureAwait(false), 0, content.DeduplicationKey);
            }
        }

        return JobStepResult.Completed(0, 0, "no idea is true now");
    }

    /// <summary>0 for another form and another game, 1 for the same game, 2 for the same form, 3 for both.</summary>
    private static int LikenessOf(PriceIdeaOptions idea, PriceIdeaOptions? last) =>
        (idea.Kind == last?.Kind ? 2 : 0) + (idea.First.Game == last?.First.Game ? 1 : 0);

    /// <summary>The keys without the day, the channel and the language.</summary>
    private static HashSet<string> IdeasOf(IReadOnlyList<string> keys) =>
        keys.Where(key => key.StartsWith(PriceIdeaWriter.PostType + ":", StringComparison.Ordinal))
            .Select(key => string.Join(':', key.Split(':').Take(2)))
            .ToHashSet(StringComparer.Ordinal);
}
