using VirtualEconomyIndex.Domain.Site;

namespace VirtualEconomyIndex.Worker.Jobs.IndexStateEvaluationJob.Steps;

/// <summary>
/// The state of one page (task ING-040 step 5 as amended by SEO-2 of 2026-12-20), through <see cref="IndexStateRule"/>:
/// <list type="bullet">
/// <item><c>Hidden</c> only when the entity has no data at all (no reference price, no marketplace price and no daily close) and the page was never released.
/// An index page explains what the index measures, so it opens before the first value.</item>
/// <item><c>NoIndex</c> when pruned, when its inbound links are below <c>LinkGraph:MinimumInboundLinks</c>, or when it does not qualify.
/// The links do not count for a page in a cohort before <c>IndexationGate:FirstInboundLinkCohort</c>.</item>
/// <item><c>Indexable</c> when its cohort is <c>Open</c> or <c>Closed</c> and it passes, or it was <c>Indexable</c> and has failed for
/// fewer than <c>Pruning:FailedDataQualityDays</c> days (product specification section 2.3); a page of a
/// marketplace that is no longer displayed answers 404 at once, so it has no such grace, and neither has a version page that repeats the item page, or a list whose items have all moved away.</item>
/// <item>A variant page qualifies only when its parent item page is <c>Indexable</c> (product specification section 3.5), and a
/// comparison only when both marketplace profiles are (section 3.13).</item>
/// <item>While <c>IndexationGate:Paused</c> is true no page newly becomes <c>Indexable</c>. A released page is never <c>Hidden</c>.</item>
/// </list>
/// </summary>
internal static class PageStateDecider
{
    public static IndexState Decide(PageStateRow row, DateOnly today, IndexStateEvaluationSharedThresholds thresholds, bool paused)
    {
        ArgumentNullException.ThrowIfNull(row);
        ArgumentNullException.ThrowIfNull(thresholds);

        var inGracePeriod = row.State == IndexState.Indexable && !row.IsSwitchedOff
            && row.FailedSinceDate is { } failedSince
            && today.DayNumber - failedSince.DayNumber < thresholds.FailedDataQualityDays;
        var input = new IndexStateRuleInput(
            IsEditorialOrStatic: false,
            HasEverHadPrice: row.HasData,
            WasReleasedBefore: row.WasReleased,
            PassesDataQuality: (row.PassesDataQuality && row.ParentQualifies) || inGracePeriod,
            CohortStatus: row.CohortStatus,
            IsPruned: row.IsPruned,
            InboundLinkCount: row.CohortNumber is { } number && number < thresholds.FirstInboundLinkCohort ? null : row.InboundLinkCount,
            MinimumInboundLinks: thresholds.MinimumInboundLinks);
        var state = IndexStateRule.Evaluate(input);

        if (state == IndexState.Indexable && paused && row.State != IndexState.Indexable)
        {
            state = IndexState.NoIndex;
        }

        if (state == IndexState.Hidden && row.WasReleased)
        {
            state = IndexState.NoIndex;
        }

        return state;
    }
}

/// <summary>What the state step reads for one page row.</summary>
internal sealed record PageStateRow(
    int PageIdentifier,
    string PageType,
    int? EntityIdentifier,
    short? GameIdentifier,
    IndexState State,
    bool PassesDataQuality,
    DateOnly? FailedSinceDate,
    bool WasReleased,
    ReleaseCohortStatus? CohortStatus,
    bool IsPruned,
    int? InboundLinkCount,
    bool HasData,
    int? TagItemIdentifier,
    bool ParentQualifies = true,
    short? CohortNumber = null,
    bool IsSwitchedOff = false);
