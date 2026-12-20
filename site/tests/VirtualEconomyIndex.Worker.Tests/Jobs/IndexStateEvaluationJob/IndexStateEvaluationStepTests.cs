using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Time.Testing;
using VirtualEconomyIndex.Domain.Site;
using VirtualEconomyIndex.Worker.Jobs.IndexStateEvaluationJob;
using VirtualEconomyIndex.Worker.Jobs.IndexStateEvaluationJob.Steps;
using VirtualEconomyIndex.Worker.Scheduling;
using Job = VirtualEconomyIndex.Worker.Jobs.IndexStateEvaluationJob.IndexStateEvaluationJob;

namespace VirtualEconomyIndex.Worker.Tests.Jobs.IndexStateEvaluationJob;

/// <summary>The state decision, the data-quality bookkeeping, the cache tags and the step loop of task ING-040.</summary>
public sealed class IndexStateEvaluationStepTests
{
    private static readonly DateOnly Today = new(2027, 1, 1);
    private static readonly IndexStateEvaluationSharedThresholds Thresholds = new(360, 5, 14);

    [Fact]
    public void A_page_without_any_data_that_was_never_released_is_hidden() =>
        Assert.Equal(IndexState.Hidden, Decide(Row() with { HasData = false }));

    [Fact]
    public void A_page_with_data_is_served_as_noindex_from_its_first_evaluation() =>
        Assert.Equal(IndexState.NoIndex, Decide(Row()));

    [Fact]
    public void A_released_page_is_never_hidden() =>
        Assert.Equal(IndexState.NoIndex, Decide(Row() with { HasData = false, WasReleased = true, State = IndexState.Indexable }));

    [Fact]
    public void A_passing_page_in_an_open_cohort_with_enough_links_is_indexable() =>
        Assert.Equal(IndexState.Indexable, Decide(Row() with { PassesDataQuality = true, WasReleased = true, CohortStatus = ReleaseCohortStatus.Open, InboundLinkCount = 5 }));

    [Fact]
    public void A_page_with_four_inbound_links_is_not_made_indexable() =>
        Assert.Equal(IndexState.NoIndex, Decide(Row() with { PassesDataQuality = true, WasReleased = true, CohortStatus = ReleaseCohortStatus.Open, InboundLinkCount = 4 }));

    [Fact]
    public void A_pruned_page_stays_noindex() =>
        Assert.Equal(IndexState.NoIndex, Decide(Row() with { PassesDataQuality = true, WasReleased = true, CohortStatus = ReleaseCohortStatus.Open, IsPruned = true }));

    [Theory]
    [InlineData(5, IndexState.Indexable)]
    [InlineData(13, IndexState.Indexable)]
    [InlineData(14, IndexState.NoIndex)]
    public void A_released_page_that_fails_keeps_indexable_for_fewer_than_fourteen_days(int failingDays, IndexState expected) =>
        Assert.Equal(expected, Decide(Row() with
        {
            State = IndexState.Indexable,
            WasReleased = true,
            CohortStatus = ReleaseCohortStatus.Open,
            PassesDataQuality = false,
            FailedSinceDate = Today.AddDays(-failingDays),
        }));

    [Fact]
    public void A_paused_gate_makes_no_page_newly_indexable_but_keeps_an_indexable_one()
    {
        var qualifying = Row() with { PassesDataQuality = true, WasReleased = true, CohortStatus = ReleaseCohortStatus.Open };

        Assert.Equal(IndexState.NoIndex, PageStateDecider.Decide(qualifying, Today, Thresholds, paused: true));
        Assert.Equal(IndexState.Indexable, PageStateDecider.Decide(qualifying with { State = IndexState.Indexable }, Today, Thresholds, paused: true));
    }

    [Fact]
    public void A_variant_qualifies_only_when_its_parent_item_becomes_indexable_in_the_same_run()
    {
        var item = Row() with { PageIdentifier = 1, EntityIdentifier = 10, TagItemIdentifier = 10, PassesDataQuality = true, WasReleased = true, CohortStatus = ReleaseCohortStatus.Open };
        var variant = Row() with { PageIdentifier = 2, PageType = "Variant", EntityIdentifier = 20, TagItemIdentifier = 10, PassesDataQuality = true, WasReleased = true, CohortStatus = ReleaseCohortStatus.Open };

        var both = StateStep.DecideAll([variant, item], Today, Thresholds, paused: false);
        var parentFails = StateStep.DecideAll([variant, item with { PassesDataQuality = false }], Today, Thresholds, paused: false);

        Assert.Equal(IndexState.Indexable, both.Single(decision => decision.Row.PageIdentifier == 2).State);
        Assert.Equal(IndexState.NoIndex, parentFails.Single(decision => decision.Row.PageIdentifier == 2).State);
    }

    [Fact]
    public void A_pass_turning_into_a_fail_records_today_and_a_continuing_fail_keeps_its_date()
    {
        var earlier = Today.AddDays(-3);
        var stored = new List<StoredDataQuality>
        {
            new(1, 100, true, null, null),
            new(2, 200, false, "old", earlier),
            new(3, 300, false, "x", earlier),
            new(4, 400, true, null, null),
        };
        var results = new List<PageDataQualityResult>
        {
            new(100, false, "new"),
            new(200, false, "still failing"),
            new(300, true, null),
            new(400, true, null),
        };

        var changes = DataQualityStep.ComputeChanges(results, stored, Today);

        Assert.Equal(
            [new DataQualityChange(1, false, "new", Today), new DataQualityChange(2, false, "still failing", earlier), new DataQualityChange(3, true, null, null)],
            changes);
    }

    [Fact]
    public void Rules_run_in_page_type_order_so_lists_and_collections_read_this_runs_item_results()
    {
        var ordered = DataQualityStep.OrderRules([new NamedRule("Movers"), new NamedRule("Collection"), new NamedRule("Item"), new NamedRule("ItemList")]);

        Assert.Equal(["Item", "Collection", "ItemList", "Movers"], ordered.Select(rule => rule.PageType));
    }

    [Fact]
    public void Item_tags_collapse_to_the_game_price_tag_above_the_limit()
    {
        var rows = Enumerable.Range(1, 3).Select(item => Row() with { PageIdentifier = item, EntityIdentifier = item, TagItemIdentifier = item }).ToList();
        var index = Row() with { PageType = "Index", EntityIdentifier = 2, TagItemIdentifier = null };
        var movers = Row() with { PageType = "Movers", EntityIdentifier = 1, TagItemIdentifier = null };

        Assert.Equal(["item:1", "item:2", "item:3", "index:2", "prices:1"], StateStep.CacheTagsFor([.. rows, index, movers], 3));
        Assert.Equal(["prices:1", "index:2"], StateStep.CacheTagsFor([.. rows, index, movers], 2));
    }

    [Fact]
    public async Task The_job_runs_steps_in_order_and_resumes_after_the_last_finished_step_when_the_budget_is_spent()
    {
        var now = new DateTime(2027, 1, 1, 5, 0, 0, DateTimeKind.Utc);
        var calls = new List<int>();
        var clock = new FakeTimeProvider(now);
        IIndexStateEvaluationStep[] steps = [new RecordingStep(900, calls, clock, TimeSpan.Zero), new RecordingStep(100, calls, clock, TimeSpan.FromSeconds(50)), new RecordingStep(200, calls, clock, TimeSpan.Zero)];
        var job = new Job(steps, clock, NullLogger<Job>.Instance);

        var first = await job.RunStepAsync(new JobStepContext(1, now, now.AddSeconds(45), now, null, null), CancellationToken.None);
        var later = clock.GetUtcNow().UtcDateTime;
        var second = await job.RunStepAsync(new JobStepContext(1, later, later.AddSeconds(45), now, null, first.SavedState), CancellationToken.None);

        Assert.False(first.IsComplete);
        Assert.Equal("100", first.SavedState);
        Assert.True(second.IsComplete);
        Assert.Equal([100, 200, 900], calls);
        Assert.Equal(int.MinValue, Job.ParseSavedState(null));
    }

    private static IndexState Decide(PageStateRow row) => PageStateDecider.Decide(row, Today, Thresholds, paused: false);

    private static PageStateRow Row() => new(1, "Item", 1, 1, IndexState.Hidden, false, null, false, null, false, null, true, 1);

    private sealed class NamedRule(string pageType) : IPageDataQualityRule
    {
        public string PageType => pageType;

        public Task<IReadOnlyList<PageDataQualityResult>> EvaluateAsync(DateTime nowUtc, CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyList<PageDataQualityResult>>([]);
    }

    private sealed class RecordingStep(int order, List<int> calls, FakeTimeProvider clock, TimeSpan duration) : IIndexStateEvaluationStep
    {
        public int Order => order;

        public Task<int> ExecuteAsync(DateTime nowUtc, CancellationToken cancellationToken)
        {
            calls.Add(order);
            clock.Advance(duration);
            return Task.FromResult(1);
        }
    }
}
