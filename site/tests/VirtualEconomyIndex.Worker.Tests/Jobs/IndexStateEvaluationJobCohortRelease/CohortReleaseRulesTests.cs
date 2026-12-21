using Microsoft.Extensions.Configuration;
using VirtualEconomyIndex.Domain.Site;
using VirtualEconomyIndex.Worker.Jobs.IndexStateEvaluationJobCohortRelease;

namespace VirtualEconomyIndex.Worker.Tests.Jobs.IndexStateEvaluationJobCohortRelease;

/// <summary>The pure decisions, the fragment and the option checks of the cohort release step (ING-050).</summary>
public sealed class CohortReleaseRulesTests
{
    private static readonly DateTime OpenedAt = new(2027, 1, 4, 5, 0, 0, DateTimeKind.Utc);

    [Fact]
    public void The_fragment_holds_the_documented_values_and_matches_the_defaults()
    {
        var options = new ConfigurationBuilder()
            .AddJsonFile(Path.Combine(AppContext.BaseDirectory, "Configuration", "Worker.IndexStateCohortRelease.json"), optional: false)
            .Build().GetSection(CohortReleaseOptions.SectionName).Get<CohortReleaseOptions>()!;

        Assert.False(options.OpenFirstCohort);
        Assert.False(options.Cohorts.RequireIndexationThreshold);
        Assert.Equal((60, 30), (options.MaximumReleaseDayPages, options.ReleaseDayWindowDays));
        Assert.Equal((4, 500m, 30), (options.FirstVariantCohort, options.VariantMinimumMedianPrice, options.VariantMedianPriceDays));
        Assert.Equal(500, options.CohortFillBatchSize);
        Assert.Equal((40, 20, 8), (options.CohortQuotas["1"]["Container"], options.CohortQuotas["1"]["Collection"], options.CohortQuotas["1"]["Marketplace"]));
        Assert.Empty(options.Validate(new(options)));
    }

    [Theory]
    [InlineData("first", "Item", 1)]
    [InlineData("1", "Case", 1)]
    [InlineData("1", "Content", 1)]
    [InlineData("1", "Item", -1)]
    public void A_quota_that_names_no_cohort_or_no_programmatic_page_type_is_refused(string cohort, string pageType, int quota)
    {
        var options = new CohortReleaseOptions { CohortQuotas = new() { [cohort] = new() { [pageType] = quota } } };

        Assert.Single(options.Validate(new(options)));
    }

    [Fact]
    public void Pages_written_by_hand_are_not_released_through_cohorts()
    {
        Assert.DoesNotContain("Content", CohortReleaseRules.CohortPageTypes);
        Assert.DoesNotContain("Tool", CohortReleaseRules.CohortPageTypes);
        Assert.DoesNotContain("Static", CohortReleaseRules.CohortPageTypes);
        Assert.Contains("Item", CohortReleaseRules.CohortPageTypes);
    }

    [Fact]
    public void The_pilot_cohort_is_outside_the_sequence()
    {
        var sequence = CohortReleaseRules.Sequence([Planned(90), Planned(2), Planned(1)]);

        Assert.Equal([1, 2], sequence.Select(cohort => (int)cohort.CohortNumber));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Cohort_one_opens_only_when_the_switch_is_on(bool openFirstCohort)
    {
        var opening = CohortReleaseRules.FindOpening([Planned(1), Planned(2)], [], openFirstCohort, requireIndexationThreshold: true);

        Assert.Equal(openFirstCohort, opening is not null);
        Assert.Null(opening?.Close);
        Assert.Equal(openFirstCohort ? 1 : null, opening?.Open.CohortNumber);
    }

    [Fact]
    public void Cohort_one_does_not_open_again_once_a_cohort_was_opened()
    {
        Assert.Null(CohortReleaseRules.FindOpening([Closed(1), Planned(2)], [], openFirstCohort: true, requireIndexationThreshold: false));
    }

    [Fact]
    public void A_full_cohort_closes_and_the_next_opens_and_a_cohort_with_free_places_stays()
    {
        var opening = CohortReleaseRules.FindOpening([Open(1, 10), Planned(2)], [], openFirstCohort: false, requireIndexationThreshold: false);

        Assert.Equal((1, 2), (opening!.Close!.CohortNumber, opening.Open.CohortNumber));
        Assert.Null(CohortReleaseRules.FindOpening([Open(1, 9), Planned(2)], [], openFirstCohort: false, requireIndexationThreshold: false));
        Assert.Null(CohortReleaseRules.FindOpening([Closed(1), Open(2, 10)], [], openFirstCohort: false, requireIndexationThreshold: false));
    }

    [Theory]
    [InlineData(IndexationCheckDecision.OpenNextCohort, 5, 5, true)]
    [InlineData(IndexationCheckDecision.OpenNextCohort, 4, 5, false)] // The closed cohort's check is of the opening day.
    [InlineData(IndexationCheckDecision.OpenNextCohort, 5, 3, false)] // The open cohort's check is older than the opening.
    [InlineData(IndexationCheckDecision.Hold, 5, 5, false)]
    [InlineData(IndexationCheckDecision.Stall, 5, 5, false)]
    public void With_the_threshold_every_opened_cohort_needs_a_newer_check_that_allows_it(IndexationCheckDecision closedDecision, int closedDay, int openDay, bool expected)
    {
        CohortRow[] sequence = [Closed(1), Open(2, 10), Planned(3)];
        CohortCheck[] checks =
        [
            new(1, new DateOnly(2027, 1, closedDay), closedDecision),
            new(2, new DateOnly(2027, 1, openDay), IndexationCheckDecision.OpenNextCohort),
        ];

        Assert.Equal(expected, CohortReleaseRules.FindOpening(sequence, checks, openFirstCohort: false, requireIndexationThreshold: true) is not null);
        Assert.Null(CohortReleaseRules.FindOpening(sequence, checks[..1], openFirstCohort: false, requireIndexationThreshold: true));
    }

    [Fact]
    public void Variants_wait_for_the_first_variant_cohort_and_a_type_at_its_quota_is_left_out()
    {
        var options = new CohortReleaseOptions { CohortQuotas = new() { ["1"] = new() { ["Container"] = 2 } } };
        var full = new Dictionary<string, int> { ["Container"] = 2 };

        var first = CohortReleaseRules.OpenPageTypes(Open(1, 0), full, options);
        var fourth = CohortReleaseRules.OpenPageTypes(Open(4, 0), full, options);

        Assert.DoesNotContain("Variant", first);
        Assert.DoesNotContain("Container", first);
        Assert.Contains("Variant", fourth);
        Assert.Contains("Container", fourth);
    }

    [Fact]
    public void Admission_keeps_the_order_and_stops_at_the_quota_and_at_the_size_limit()
    {
        var options = new CohortReleaseOptions { CohortQuotas = new() { ["1"] = new() { ["Container"] = 2 } } };
        CohortCandidate[] candidates = [new(1, "Container"), new(2, "Container"), new(3, "Item"), new(4, "Item"), new(5, "Item")];

        var admitted = CohortReleaseRules.Admit(Open(1, 7), candidates, new Dictionary<string, int> { ["Container"] = 1 }, options);

        Assert.Equal([1, 3, 4], admitted.Select(candidate => candidate.PageIdentifier));
    }

    private static CohortRow Planned(short number) => new(number, number, 10, ReleaseCohortStatus.Planned, null, 0);

    private static CohortRow Open(short number, int pageCount) => new(number, number, 10, ReleaseCohortStatus.Open, OpenedAt, pageCount);

    private static CohortRow Closed(short number) => new(number, number, 10, ReleaseCohortStatus.Closed, OpenedAt.AddDays(-7), 10);
}
