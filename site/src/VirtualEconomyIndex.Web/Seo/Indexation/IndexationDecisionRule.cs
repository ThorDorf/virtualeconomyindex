using VirtualEconomyIndex.Domain.Site;

namespace VirtualEconomyIndex.Web.Seo.Indexation;

/// <summary>The decision of the weekly check by search playbook sections 2.5 and 2.6; a pure function of the entry and the thresholds.</summary>
public static class IndexationDecisionRule
{
    private const decimal PercentFactor = 100m;

    /// <summary>
    /// Returns the entry with both shares, <c>passes_all_checks</c> and <c>decision</c> filled in. <c>Stall</c> when the indexed
    /// share is below <see cref="IndexationDecisionOptions.StallIndexedPercent"/> at <see cref="IndexationDecisionOptions.StallAfterDays"/>
    /// or the crawled-not-indexed share is above <see cref="IndexationDecisionOptions.StallCrawledNotIndexedPercent"/>;
    /// <c>OpenNextCohort</c> when every threshold passes and no link graph, Core Web Vitals or search engine update check is null or false;
    /// otherwise <c>Hold</c>.
    /// </summary>
    public static IndexationCheckEntry Decide(IndexationCheckEntry entry, IndexationDecisionOptions options)
    {
        ArgumentNullException.ThrowIfNull(entry);
        ArgumentNullException.ThrowIfNull(options);

        var indexedShare = Share(entry.IndexedPageCount, entry.SubmittedPageCount);
        var crawledNotIndexedShare = Share(entry.CrawledNotIndexedPageCount, entry.SubmittedPageCount);
        var indexedPercent = indexedShare * PercentFactor;
        var crawledNotIndexedPercent = crawledNotIndexedShare * PercentFactor;

        var stalled = (indexedPercent < options.StallIndexedPercent && entry.CohortAgeDays >= options.StallAfterDays)
            || crawledNotIndexedPercent > options.StallCrawledNotIndexedPercent;
        var passesAllChecks = indexedPercent >= options.RequiredIndexedPercent
            && entry.CohortAgeDays >= options.MinimumCohortAgeDays
            && crawledNotIndexedPercent <= options.MaximumCrawledNotIndexedPercent
            && entry.PassesLinkGraphCheck == true
            && entry.PassesCoreWebVitals == true
            && entry.PassesSearchEngineUpdateCheck == true;

        var decision = stalled
            ? IndexationCheckDecision.Stall
            : passesAllChecks ? IndexationCheckDecision.OpenNextCohort : IndexationCheckDecision.Hold;
        return entry with
        {
            IndexedShare = indexedShare,
            CrawledNotIndexedShare = crawledNotIndexedShare,
            PassesAllChecks = passesAllChecks,
            Decision = decision,
        };
    }

    private static decimal Share(int count, int submitted)
    {
        return submitted <= 0 ? 0m : Math.Round((decimal)count / submitted, 4, MidpointRounding.AwayFromZero);
    }
}
