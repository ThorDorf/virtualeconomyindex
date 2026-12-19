using VirtualEconomyIndex.Domain.Site;
using VirtualEconomyIndex.Web.Seo.Indexation;

namespace VirtualEconomyIndex.Web.Tests.Seo.Indexation;

/// <summary>The decision of <see cref="IndexationDecisionRule"/> by search playbook sections 2.5 and 2.6.</summary>
public sealed class IndexationDecisionRuleTests
{
    private static readonly IndexationDecisionOptions Options = new()
    {
        RequiredIndexedPercent = 70,
        MinimumCohortAgeDays = 14,
        MaximumCrawledNotIndexedPercent = 20,
        StallIndexedPercent = 40,
        StallCrawledNotIndexedPercent = 30,
        StallAfterDays = 28,
    };

    [Theory]
    [InlineData(700, 100, 14, true, true, true, IndexationCheckDecision.OpenNextCohort)]
    [InlineData(690, 100, 14, true, true, true, IndexationCheckDecision.Hold)]
    [InlineData(700, 100, 13, true, true, true, IndexationCheckDecision.Hold)]
    [InlineData(700, 201, 14, true, true, true, IndexationCheckDecision.Hold)]
    [InlineData(700, 200, 14, true, true, true, IndexationCheckDecision.OpenNextCohort)]
    [InlineData(390, 100, 28, true, true, true, IndexationCheckDecision.Stall)]
    [InlineData(390, 100, 27, true, true, true, IndexationCheckDecision.Hold)]
    [InlineData(400, 100, 28, true, true, true, IndexationCheckDecision.Hold)]
    [InlineData(600, 310, 14, true, true, true, IndexationCheckDecision.Stall)]
    [InlineData(600, 300, 14, true, true, true, IndexationCheckDecision.Hold)]
    [InlineData(700, 100, 14, true, null, true, IndexationCheckDecision.Hold)]
    [InlineData(700, 100, 14, true, false, true, IndexationCheckDecision.Hold)]
    [InlineData(700, 100, 14, true, true, null, IndexationCheckDecision.Hold)]
    [InlineData(700, 100, 14, null, true, true, IndexationCheckDecision.Hold)]
    [InlineData(700, 100, 14, false, true, true, IndexationCheckDecision.Hold)]
    public void Decide_follows_the_thresholds(
        int indexed,
        int crawledNotIndexed,
        int cohortAgeDays,
        bool? linkGraph,
        bool? coreWebVitals,
        bool? searchEngineUpdate,
        IndexationCheckDecision expected)
    {
        var entry = Entry(indexed, crawledNotIndexed, cohortAgeDays, linkGraph, coreWebVitals, searchEngineUpdate);

        var decided = IndexationDecisionRule.Decide(entry, Options);

        Assert.Equal(expected, decided.Decision);
        Assert.Equal(expected == IndexationCheckDecision.OpenNextCohort, decided.PassesAllChecks);
    }

    [Fact]
    public void Decide_fills_both_shares_with_four_decimals()
    {
        var decided = IndexationDecisionRule.Decide(Entry(1, 2, 14, true, true, true, submitted: 3), Options);

        Assert.Equal(0.3333m, decided.IndexedShare);
        Assert.Equal(0.6667m, decided.CrawledNotIndexedShare);
    }

    [Fact]
    public void Decide_gives_zero_shares_when_nothing_was_submitted()
    {
        var decided = IndexationDecisionRule.Decide(Entry(0, 0, 14, true, true, true, submitted: 0), Options);

        Assert.Equal(0m, decided.IndexedShare);
        Assert.Equal(IndexationCheckDecision.Hold, decided.Decision);
    }

    private static IndexationCheckEntry Entry(
        int indexed,
        int crawledNotIndexed,
        int cohortAgeDays,
        bool? linkGraph,
        bool? coreWebVitals,
        bool? searchEngineUpdate,
        int submitted = 1000)
    {
        return new IndexationCheckEntry(
            1, new DateOnly(2027, 1, 4), IndexationCheckSourceName.ManualEntry, submitted, indexed, crawledNotIndexed, 0, 0m, 0m,
            null, null, cohortAgeDays, null, null, linkGraph, coreWebVitals, searchEngineUpdate, false, IndexationCheckDecision.Hold, null);
    }
}
