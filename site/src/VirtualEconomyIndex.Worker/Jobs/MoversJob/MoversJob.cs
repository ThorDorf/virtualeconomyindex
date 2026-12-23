using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Worker.Scheduling;

namespace VirtualEconomyIndex.Worker.Jobs.MoversJob;

/// <summary>
/// Hourly (<c>Jobs:MoversJob:IntervalSeconds</c>) recalculates the top gainers and losers per game and window (task ING-032, product
/// specification section 3.9) from <c>reference_prices</c>, whose change columns <c>ReferencePriceJob</c> fills from the history.
/// Each <c>(game, window, direction)</c> list replaces the previous one in its own transaction, and an unchanged list is not
/// rewritten, so a second run with the same input changes no row. A failure is thrown and the previous snapshot stays.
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
        var calculatedAtUtc = TruncateToSecond(timeProvider.GetUtcNow().UtcDateTime);

        var games = await store.ReadGamesAsync(cancellationToken).ConfigureAwait(false);
        var candidates = new List<MoverCandidate>();
        foreach (var game in games)
        {
            var rules = settings.RulesOf(game.Slug);
            var ofGame = await store.ReadCandidatesAsync(game.Identifier, rules, cancellationToken).ConfigureAwait(false);
            if (rules.SteadyPrices is { } steadyPrices && ofGame.Count > 0)
            {
                var ranges = (await store.ReadPriceRangesAsync([.. ofGame.Select(candidate => candidate.VariantIdentifier)], steadyPrices, calculatedAtUtc, cancellationToken).ConfigureAwait(false))
                    .ToDictionary(range => range.VariantIdentifier);
                ofGame = [.. ofGame.Where(candidate => ranges.ContainsKey(candidate.VariantIdentifier)).Select(candidate => candidate with { Ranges = ranges[candidate.VariantIdentifier] })];
            }

            candidates.AddRange(ofGame.Select(candidate => candidate with { MaximumChangePercent = rules.MaximumChangePercent }));
        }

        var lists = MoversRanking.Rank([.. games.Select(game => game.Identifier)], candidates, settings.Windows, settings.ListSize);

        var replaced = 0;
        var rows = 0;
        foreach (var list in lists)
        {
            if (await store.ReplaceAsync(list, calculatedAtUtc, cancellationToken).ConfigureAwait(false))
            {
                replaced++;
            }

            rows += list.Entries.Count;
        }

        LogCompleted(logger, candidates.Count, lists.Count, replaced, rows);
        return JobStepResult.Completed(
            rows,
            0,
            $"Movers: {candidates.Count} eligible variants, {lists.Count} lists, {replaced} replaced, {rows} rows");
    }

    private static DateTime TruncateToSecond(DateTime value) =>
        new(value.Ticks - (value.Ticks % TimeSpan.TicksPerSecond), DateTimeKind.Utc);

    [LoggerMessage(EventId = 1, Level = LogLevel.Information, Message = "Movers: {EligibleCount} eligible variants, {ListCount} lists, {ReplacedCount} replaced, {RowCount} rows.")]
    private static partial void LogCompleted(ILogger logger, int eligibleCount, int listCount, int replacedCount, int rowCount);
}
