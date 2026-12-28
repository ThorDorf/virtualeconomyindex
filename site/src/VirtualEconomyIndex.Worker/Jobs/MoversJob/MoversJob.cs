using System.Globalization;
using System.Text.Json;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Worker.Scheduling;

namespace VirtualEconomyIndex.Worker.Jobs.MoversJob;

/// <summary>
/// Hourly (<c>Jobs:MoversJob:IntervalSeconds</c>) recalculates the top gainers and losers per game and window (task ING-032, product
/// specification section 3.9) from <c>reference_prices</c>, whose change columns <c>ReferencePriceJob</c> fills from the history.
/// Each <c>(game, window, direction)</c> list replaces the previous one in its own transaction, and an unchanged list is not
/// rewritten, so a second run with the same input changes no row. A step takes as many games as fit in its time, and the next one goes on
/// after them. A failure is thrown and the previous snapshot stays.
/// </summary>
public sealed partial class MoversJob(
    IMoversStore store,
    IOptions<MoversJobOptions> options,
    TimeProvider timeProvider,
    ILogger<MoversJob> logger) : IBackgroundJob
{
    public string Name => nameof(MoversJob);

    public async Task<JobStepResult> RunStepAsync(JobStepContext context, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(context);
        var settings = options.Value;
        var state = context.SavedState is null
            ? new MoversJobState(0, 0)
            : JsonSerializer.Deserialize<MoversJobState>(context.SavedState) ?? throw new InvalidOperationException("The saved state of MoversJob is empty.");
        var games = (await store.ReadGamesAsync(cancellationToken).ConfigureAwait(false)).Where(game => game.Identifier > state.LastGame).ToList();
        var done = 0;
        while (done < games.Count && (done == 0 || timeProvider.GetUtcNow().UtcDateTime < context.DeadlineUtc))
        {
            var rowCount = await ReplaceListsAsync(games[done], settings, cancellationToken).ConfigureAwait(false);
            state = new MoversJobState(games[done].Identifier, state.RowCount + rowCount);
            done++;
        }

        var summary = string.Create(CultureInfo.InvariantCulture, $"Movers: {state.RowCount} rows so far, {games.Count - done} games to go.");
        return done == games.Count
            ? JobStepResult.Completed(state.RowCount, 0, summary)
            : JobStepResult.Continue(JsonSerializer.Serialize(state), state.RowCount, 0, games.Count - done, summary);
    }

    /// <summary>Ranks one game and replaces its lists; returns the number of rows they have.</summary>
    private async Task<int> ReplaceListsAsync(MoversGame game, MoversJobOptions settings, CancellationToken cancellationToken)
    {
        var calculatedAtUtc = TruncateToSecond(timeProvider.GetUtcNow().UtcDateTime);
        var candidates = await store
            .ReadCheckedCandidatesAsync(game.Identifier, settings.RulesOf(game.Slug), calculatedAtUtc, only: null, cancellationToken)
            .ConfigureAwait(false);
        var lists = MoversRanking.Rank([game.Identifier], candidates, settings.Windows, settings.ListSize);
        var replaced = 0;
        foreach (var list in lists)
        {
            if (await store.ReplaceAsync(list, calculatedAtUtc, cancellationToken).ConfigureAwait(false))
            {
                replaced++;
            }
        }

        var rowCount = lists.Sum(list => list.Entries.Count);
        LogCompleted(logger, game.Slug, candidates.Count, lists.Count, replaced, rowCount);
        return rowCount;
    }

    private static DateTime TruncateToSecond(DateTime value) =>
        new(value.Ticks - (value.Ticks % TimeSpan.TicksPerSecond), DateTimeKind.Utc);

    [LoggerMessage(EventId = 1, Level = LogLevel.Information, Message = "Movers of {GameSlug}: {EligibleCount} eligible variants, {ListCount} lists, {ReplacedCount} replaced, {RowCount} rows.")]
    private static partial void LogCompleted(ILogger logger, string gameSlug, int eligibleCount, int listCount, int replacedCount, int rowCount);
}
