namespace VirtualEconomyIndex.Worker.Jobs.IndexStateEvaluationJob.Rules;

/// <summary>
/// The shared definitions of task ING-040 step 4, as pure functions so that each rule decides the same way:
/// <list type="bullet">
/// <item>A current marketplace is a displayed one whose summary has a price seen within <c>Freshness:StaleAfterMinutes</c> (counted in SQL).</item>
/// <item>N days of history means a <c>reference_price_daily</c> close on at least N of the most recent N plus
/// <c>IndexationGate:MaximumHistoryGapDays</c> complete days (yesterday back; today is still open and is not counted).</item>
/// <item>For a page whose game update was published at most <c>IndexationGate:ReleaseHistoryExceptionDays</c> ago, history means
/// a close on every complete day since the publication date.</item>
/// </list>
/// </summary>
public static class DataQualityCriteria
{
    /// <summary>The longest <c>data_quality_reason</c> (data model section 2.4).</summary>
    public const int MaximumReasonLength = 200;

    /// <summary>The first day of the history window: today minus (minimum days plus gap days). The window ends yesterday.</summary>
    public static DateOnly HistoryWindowStart(DateOnly today, int minimumHistoryDays, int maximumHistoryGapDays) =>
        today.AddDays(-(minimumHistoryDays + maximumHistoryGapDays));

    /// <summary>
    /// Whether the history requirement is met. <paramref name="releasePublishedOn"/> is set only for a page whose release is still
    /// inside the exception window; then <paramref name="closesSinceRelease"/> must cover every complete day since publication.
    /// </summary>
    public static bool HistoryPasses(
        int closesInWindow,
        int minimumHistoryDays,
        DateOnly? releasePublishedOn,
        int closesSinceRelease,
        DateOnly today)
    {
        if (releasePublishedOn is { } publishedOn)
        {
            var completeDays = Math.Max(0, today.DayNumber - publishedOn.DayNumber);
            return closesSinceRelease >= completeDays;
        }

        return closesInWindow >= minimumHistoryDays;
    }

    /// <summary>The reasons of the marketplace and history parts of PROD-5, in that order; empty when both pass.</summary>
    public static List<string> MarketplaceAndHistoryFailures(
        int currentMarketplaces,
        int minimumMarketplaces,
        int closesInWindow,
        int minimumHistoryDays,
        DateOnly? releasePublishedOn,
        int closesSinceRelease,
        DateOnly today)
    {
        var failures = new List<string>();
        if (currentMarketplaces < minimumMarketplaces)
        {
            failures.Add($"{currentMarketplaces} of {minimumMarketplaces} marketplaces with a current price");
        }

        if (!HistoryPasses(closesInWindow, minimumHistoryDays, releasePublishedOn, closesSinceRelease, today))
        {
            failures.Add(releasePublishedOn is null
                ? $"{closesInWindow} of {minimumHistoryDays} days of history"
                : $"history incomplete since release on {releasePublishedOn:yyyy-MM-dd}");
        }

        return failures;
    }

    /// <summary>A pass when <paramref name="failures"/> is empty; otherwise a fail whose reason joins them, cut to 200 characters.</summary>
    public static PageDataQualityResult ToResult(int entityIdentifier, IReadOnlyList<string> failures)
    {
        ArgumentNullException.ThrowIfNull(failures);
        return failures.Count == 0
            ? new PageDataQualityResult(entityIdentifier, true, null)
            : new PageDataQualityResult(entityIdentifier, false, CutReason(string.Join("; ", failures)));
    }

    /// <summary>Cuts a reason to <see cref="MaximumReasonLength"/> characters.</summary>
    public static string CutReason(string reason)
    {
        ArgumentNullException.ThrowIfNull(reason);
        return reason.Length <= MaximumReasonLength ? reason : reason[..MaximumReasonLength];
    }
}
