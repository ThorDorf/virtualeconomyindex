using System.Globalization;
using System.Text.Json;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Domain.Indexes;
using VirtualEconomyIndex.Worker.Scheduling;

namespace VirtualEconomyIndex.Worker.Jobs.MoversJob;

/// <summary>
/// Hourly, recalculates the top gainers and losers per game and window (architecture section 4.2; task ING-032). Per game one
/// read of <c>reference_prices</c> serves every window; per <c>(game, window, direction)</c> the previous snapshot is replaced in
/// one transaction, so a failure keeps it. Games are walked one at a time; a step stops at its deadline and the next call resumes
/// after the last game finished. Every snapshot of a run carries the same <c>calculated_at_utc</c>, so a repeated step leaves the
/// same rows. A failure is thrown, so the runner records <c>Failed</c> and the next scheduled run retries.
/// </summary>
public sealed partial class MoversJob(
    IMoversStore store,
    IOptions<MoversJobOptions> options,
    TimeProvider timeProvider,
    ILogger<MoversJob> logger) : IBackgroundJob
{
    private static readonly MoversDirection[] Directions = [MoversDirection.Gainers, MoversDirection.Losers];

    public string Name => nameof(MoversJob);

    public async Task<JobStepResult> RunStepAsync(JobStepContext context, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(context);

        var settings = options.Value;
        var windows = settings.EffectiveWindows;
        var state = context.SavedState is null
            ? new MoversJobState(StartOfSecond(timeProvider.GetUtcNow().UtcDateTime), 0, 0, 0, 0, 0)
            : JsonSerializer.Deserialize<MoversJobState>(context.SavedState)
                ?? throw new InvalidOperationException("The saved state of MoversJob is empty.");

        var calculatedAtUtc = DateTime.SpecifyKind(state.CalculatedAtUtc, DateTimeKind.Utc);
        var games = await store.ReadGameIdentifiersAsync(cancellationToken).ConfigureAwait(false);
        var stepGameCount = 0;

        foreach (var game in games.Where(game => game > state.LastGameIdentifier))
        {
            if (stepGameCount > 0 && timeProvider.GetUtcNow().UtcDateTime >= context.DeadlineUtc)
            {
                return JobStepResult.Continue(
                    JsonSerializer.Serialize(state),
                    stepGameCount,
                    0,
                    games.Count(remaining => remaining > state.LastGameIdentifier),
                    string.Create(
                        CultureInfo.InvariantCulture,
                        $"Recalculated {state.GameCount} games so far ({state.SnapshotCount} lists, {state.EntryCount} entries); more to go."));
            }

            var candidates = await store.ReadCandidatesAsync(game, cancellationToken).ConfigureAwait(false);
            var replacedCount = 0;
            var entryCount = 0;
            foreach (var window in windows)
            {
                foreach (var direction in Directions)
                {
                    var entries = MoversSelector.Select(candidates, window, direction, settings);
                    if (await store.ReplaceSnapshotAsync(game, window, direction, entries, calculatedAtUtc, cancellationToken).ConfigureAwait(false))
                    {
                        replacedCount++;
                    }

                    entryCount += entries.Count;
                }
            }

            stepGameCount++;
            state = state with
            {
                LastGameIdentifier = game,
                GameCount = state.GameCount + 1,
                SnapshotCount = state.SnapshotCount + (windows.Count * Directions.Length),
                ReplacedSnapshotCount = state.ReplacedSnapshotCount + replacedCount,
                EntryCount = state.EntryCount + entryCount,
            };
        }

        LogCompleted(logger, calculatedAtUtc, state.GameCount, state.SnapshotCount, state.ReplacedSnapshotCount, state.EntryCount);
        return JobStepResult.Completed(
            stepGameCount,
            0,
            string.Create(
                CultureInfo.InvariantCulture,
                $"Recalculated {state.GameCount} games at {calculatedAtUtc:yyyy-MM-dd HH:mm}: {state.SnapshotCount} lists ({state.ReplacedSnapshotCount} replaced), {state.EntryCount} entries."));
    }

    /// <summary><c>calculated_at_utc</c> is a <c>DATETIME(0)</c>: the stamp has no fraction of a second.</summary>
    internal static DateTime StartOfSecond(DateTime utc)
    {
        return new DateTime(utc.Year, utc.Month, utc.Day, utc.Hour, utc.Minute, utc.Second, DateTimeKind.Utc);
    }

    [LoggerMessage(
        EventId = 1,
        Level = LogLevel.Information,
        Message = "Movers run of {CalculatedAtUtc:yyyy-MM-dd HH:mm}: {GameCount} games, {SnapshotCount} lists, {ReplacedSnapshotCount} replaced, {EntryCount} entries.")]
    private static partial void LogCompleted(ILogger logger, DateTime calculatedAtUtc, int gameCount, int snapshotCount, int replacedSnapshotCount, int entryCount);
}
