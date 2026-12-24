using VirtualEconomyIndex.Domain.Indexes;

namespace VirtualEconomyIndex.Worker.Jobs.IndexDailyCloseJob;

/// <summary>The pure decisions of the daily close (task ING-036); every formula is a calculator call (rule 10).</summary>
public static class IndexDailyCloseRules
{
    /// <summary>
    /// The price of a constituent for the close of <paramref name="day"/>: its close of that day (fresh), else its newest earlier
    /// close (carried, with the days since that close), else no price.
    /// A close far from the two before it waits for a second day (<see cref="SteadyPrice"/>).
    /// </summary>
    public static ConstituentPrice ToConstituentPrice(ConstituentCloseRow row, DateOnly day, decimal maximumUnconfirmedChangePercent)
    {
        ArgumentNullException.ThrowIfNull(row);
        if (row.LatestClosePrice is not { } close || row.LatestCloseDate is not { } closeDate)
        {
            return new ConstituentPrice(row.VariantIdentifier, row.Units, row.Weight, null, false, 0);
        }

        var age = Math.Max(0, day.DayNumber - closeDate.DayNumber);
        var steady = SteadyPrice.Of(close, row.PreviousClosePrice, row.CloseBeforePrevious, maximumUnconfirmedChangePercent);
        return new ConstituentPrice(row.VariantIdentifier, row.Units, row.Weight, steady, age == 0, age);
    }

    /// <summary>
    /// The quality gate of <c>Distribution:QualityGate</c>: coverage, live marketplaces, and the absolute change against the
    /// previous final close (no previous final close passes). A game with one official exchange needs that one only (PROD-5). Returns whether it passed and the change percent.
    /// </summary>
    public static (bool Passed, decimal? ChangePercent) EvaluateGate(
        decimal close,
        decimal coveragePercent,
        int liveMarketplaces,
        decimal? previousFinalClose,
        IndexDailyCloseJobOptions options,
        bool isInGameExchange = false)
    {
        ArgumentNullException.ThrowIfNull(options);
        decimal? change = previousFinalClose is { } previous && previous > 0m
            ? Math.Round((close - previous) / previous * 100m, 4, MidpointRounding.AwayFromZero)
            : null;
        var passed = coveragePercent >= options.MinimumPricedConstituentPercent
            && liveMarketplaces >= (isInGameExchange ? 1 : options.MinimumLiveMarketplaces)
            && (change is null || Math.Abs(change.Value) <= options.MaximumAbsoluteDailyChangePercent);
        return (passed, change);
    }

    /// <summary>
    /// Whether a move that is too large for the gate has proved real (task ING-073): the close has its coverage and live
    /// marketplaces, and so many days in a row before it, <see cref="IndexDailyCloseJobOptions.ConfirmingCloses"/>, have a
    /// provisional close with enough coverage no further from it than the largest daily change. A single wrong day has no such days after it.
    /// </summary>
    public static bool IsConfirmedMove(
        decimal close,
        DateOnly day,
        decimal coveragePercent,
        int liveMarketplaces,
        IReadOnlyCollection<ProvisionalDailyClose> earlierProvisionalCloses,
        IndexDailyCloseJobOptions options,
        bool isInGameExchange = false)
    {
        ArgumentNullException.ThrowIfNull(earlierProvisionalCloses);
        ArgumentNullException.ThrowIfNull(options);
        return EvaluateGate(close, coveragePercent, liveMarketplaces, null, options, isInGameExchange).Passed
            && Enumerable.Range(1, options.ConfirmingCloses).All(daysBefore => earlierProvisionalCloses.Any(earlier =>
                earlier.Day == day.AddDays(-daysBefore)
                && earlier.CoveragePercent >= options.MinimumPricedConstituentPercent
                && EvaluateGate(close, coveragePercent, liveMarketplaces, earlier.Value, options, isInGameExchange).Passed));
    }

    /// <summary>
    /// The weights of a rebalance through <see cref="IndexWeightingCalculator"/>: <c>Equal</c> gives equal weights; any other
    /// weighting is proportional to the weighting values, capped at <paramref name="maximumWeightPercent"/> (the definition's
    /// <c>Rule:MaximumWeightPercent</c>; no cap when absent).
    /// </summary>
    public static IReadOnlyList<decimal> Weights(string weighting, IReadOnlyList<decimal> weightingValues, decimal? maximumWeightPercent)
    {
        ArgumentNullException.ThrowIfNull(weightingValues);
        if (string.Equals(weighting?.Trim(), "Equal", StringComparison.OrdinalIgnoreCase))
        {
            return IndexWeightingCalculator.EqualWeights(weightingValues.Count);
        }

        var cap = maximumWeightPercent is { } percent ? percent / 100m : 1m;
        return IndexWeightingCalculator.CappedProportionalWeights(weightingValues, cap);
    }
}
