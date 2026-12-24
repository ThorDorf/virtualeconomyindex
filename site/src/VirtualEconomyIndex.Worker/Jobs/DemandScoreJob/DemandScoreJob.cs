using System.Globalization;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Worker.Scheduling;

namespace VirtualEconomyIndex.Worker.Jobs.DemandScoreJob;

/// <summary>
/// Every <c>Jobs:DemandScoreJob:IntervalSeconds</c> (6 hours, because the pages of a new game cannot enter a cohort before their first score) gives every item, variant and
/// container page a demand score between 0 and 1 and every gated page a release priority (task ING-041, search playbook
/// section 2.4). The work is one unit per game, then one unit for the pages that belong to no game (marketplace pages). Each unit
/// reads its inputs, scores them in memory and writes in one transaction, so a failure leaves the previous scores of that unit.
/// The job checks <see cref="JobStepContext.DeadlineUtc"/> before every unit after the first of the call and saves the next game
/// in <c>job_state</c> (<c>G{identifier}</c>, or <c>N</c> for the game-less unit). Same data gives the same scores: the calculation
/// time is midnight of the run's day. A failure is thrown.
/// </summary>
public sealed partial class DemandScoreJob : IBackgroundJob
{
    private const string GameLessState = "N";

    private readonly IDemandScoreStore store;
    private readonly IOptions<DemandScoreJobOptions> options;
    private readonly TimeProvider timeProvider;
    private readonly ILogger<DemandScoreJob> logger;

    public DemandScoreJob(
        IDemandScoreStore store,
        IOptions<DemandScoreJobOptions> options,
        TimeProvider timeProvider,
        ILogger<DemandScoreJob> logger)
    {
        this.store = store;
        this.options = options;
        this.timeProvider = timeProvider;
        this.logger = logger;
    }

    public string Name => nameof(DemandScoreJob);

    public async Task<JobStepResult> RunStepAsync(JobStepContext context, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(context);

        var settings = options.Value;
        var today = DateOnly.FromDateTime(context.RunStartedAtUtc);
        var calculatedAtUtc = today.ToDateTime(TimeOnly.MinValue);
        var scoredTypes = DemandScoreJobOptions.ScoredPageTypes;
        var fixedPriorities = settings.EntryTiers
            .Where(tier => !scoredTypes.Contains(tier.Key))
            .ToDictionary(tier => tier.Key, tier => tier.Value * 1_000_000, StringComparer.Ordinal);

        var resumeAt = ParseSavedState(context.SavedState);
        List<int?> units = [];
        if (context.SavedState != GameLessState)
        {
            var gameIdentifiers = await store.GetGameIdentifiersAsync(cancellationToken).ConfigureAwait(false);
            units.AddRange(gameIdentifiers.Where(identifier => resumeAt is null || identifier >= resumeAt).Select(identifier => (int?)identifier));
        }

        units.Add(null);

        var scored = 0;
        var unitsDone = 0;
        foreach (var unit in units)
        {
            if (unitsDone > 0 && timeProvider.GetUtcNow().UtcDateTime >= context.DeadlineUtc)
            {
                var savedState = unit is { } game ? string.Create(CultureInfo.InvariantCulture, $"G{game}") : GameLessState;
                return JobStepResult.Continue(
                    savedState,
                    scored,
                    0,
                    null,
                    string.Create(CultureInfo.InvariantCulture, $"Demand scores: {scored} pages scored in {unitsDone} units; resumes at {savedState}"));
            }

            scored += await ProcessUnitAsync(unit, today, calculatedAtUtc, settings, fixedPriorities, cancellationToken).ConfigureAwait(false);
            unitsDone++;
        }

        var summary = string.Create(CultureInfo.InvariantCulture, $"Demand scores: {scored} pages scored in {unitsDone} units; run complete");
        return JobStepResult.Completed(scored, 0, summary);
    }

    internal static int? ParseSavedState(string? savedState) =>
        savedState is { Length: > 1 } && savedState[0] == 'G'
        && int.TryParse(savedState.AsSpan(1), NumberStyles.Integer, CultureInfo.InvariantCulture, out var identifier)
            ? identifier
            : null;

    private async Task<int> ProcessUnitAsync(
        int? gameIdentifier,
        DateOnly today,
        DateTime calculatedAtUtc,
        DemandScoreJobOptions settings,
        IReadOnlyDictionary<string, int> fixedPriorities,
        CancellationToken cancellationToken)
    {
        DemandScoreGameResult? result = null;
        var usedProxy = false;
        if (gameIdentifier is { } game)
        {
            var inputs = await store.ReadInputsAsync(game, today, settings.VolumeWindowDays, cancellationToken).ConfigureAwait(false);
            usedProxy = inputs.UsedObservationProxy;
            result = DemandScoreCalculator.Calculate(inputs, settings, today);
        }

        await store.WriteAsync(gameIdentifier, calculatedAtUtc, result?.Rows ?? [], fixedPriorities, settings.WriteBatchSize, cancellationToken)
            .ConfigureAwait(false);

        if (result is not null)
        {
            LogScored(
                logger, gameIdentifier, result.Rows.Count, result.PagesWithoutVolumeData, result.ScoreAtMedian,
                result.ScoreAtNinetiethPercentile, usedProxy ? "daily observation counts" : "sales counts");
        }

        return result?.Rows.Count ?? 0;
    }

    [LoggerMessage(
        EventId = 1,
        Level = LogLevel.Information,
        Message = "Demand score of game {GameIdentifier}: {PagesScored} pages scored, {PagesWithoutVolume} without volume data, score {MedianScore} at the 50th and {NinetiethScore} at the 90th percentile, trading volume from {VolumeSource}.")]
    private static partial void LogScored(
        ILogger logger, int? gameIdentifier, int pagesScored, int pagesWithoutVolume, decimal medianScore, decimal ninetiethScore, string volumeSource);
}
