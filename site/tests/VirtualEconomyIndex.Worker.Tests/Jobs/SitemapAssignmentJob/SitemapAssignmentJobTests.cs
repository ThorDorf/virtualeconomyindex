using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.Time.Testing;
using VirtualEconomyIndex.Data.Queries;
using VirtualEconomyIndex.Domain.Site;
using VirtualEconomyIndex.Worker.Jobs.SitemapAssignmentJob;
using VirtualEconomyIndex.Worker.Scheduling;
using Job = VirtualEconomyIndex.Worker.Jobs.SitemapAssignmentJob.SitemapAssignmentJob;

namespace VirtualEconomyIndex.Worker.Tests.Jobs.SitemapAssignmentJob;

/// <summary>ING-042 rule 13 unit tests with an in-memory store: no database, no network.</summary>
public sealed class SitemapAssignmentJobTests
{
    private static readonly DateTime Now = new(2027, 1, 1, 5, 30, 0, DateTimeKind.Utc);

    private readonly FakeSitemapAssignmentStore store = new();
    private readonly RecordingCacheInvalidationEventWriter writer = new();
    private readonly FakeTimeProvider clock = new(new DateTimeOffset(Now));

    [Fact]
    public async Task TenThousandAndOnePagesOfOneSectionAndCohortGiveParts1And2()
    {
        AddPages(10001, PageType.Item, cohortNumber: 1);

        var result = await RunToCompletionAsync(CreateJob(), 1000);

        Assert.Equal(10001, result.ProcessedCount);
        Assert.Equal(10000, store.Pages.Count(page => page.SitemapFileName == "cs2-items-cohort-01-1"));
        Assert.Equal(1, store.Pages.Count(page => page.SitemapFileName == "cs2-items-cohort-01-2"));
        Assert.Equal("cs2-items-cohort-01-2", store.Pages[^1].SitemapFileName);
    }

    [Fact]
    public async Task APageThatBecameNoIndexKeepsItsNameAndNoNewPageFillsItsPlace()
    {
        AddPages(2, PageType.Item, cohortNumber: 1);
        await RunToCompletionAsync(CreateJob(), 1000);
        var first = store.Pages[0];
        first.State = IndexState.NoIndex;
        store.Pages.Add(new FakePage(100, PageType.Item) { CohortNumber = 1, State = IndexState.NoIndex });

        await RunToCompletionAsync(CreateJob(), 1000);

        Assert.Equal("cs2-items-cohort-01-1", first.SitemapFileName);
        Assert.Null(store.Pages.Single(page => page.Identifier == 100).SitemapFileName);
    }

    [Fact]
    public async Task AnAssignedNameIsNeverChangedWhateverTheMaximumBecomes()
    {
        AddPages(5, PageType.Item, cohortNumber: 2);
        await RunToCompletionAsync(CreateJob(), 1000);
        var before = store.Pages.Select(page => page.SitemapFileName).ToList();
        store.Pages.Add(new FakePage(50, PageType.Item) { CohortNumber = 2 });

        await RunToCompletionAsync(CreateJob(maximumUrlsPerFile: 2), 1000);

        Assert.Equal(before, store.Pages.Take(5).Select(page => page.SitemapFileName));
        Assert.Equal("cs2-items-cohort-02-2", store.Pages[^1].SitemapFileName);
    }

    [Fact]
    public async Task UngatedPagesGetNoCohortPartAndGatedPagesGetTwoDigits()
    {
        store.Pages.Add(new FakePage(1, PageType.Static) { GameSlug = null });
        store.Pages.Add(new FakePage(2, PageType.Content) { GameSlug = null, ContentType = "Article" });
        store.Pages.Add(new FakePage(3, PageType.Content) { GameSlug = null, ContentType = "Legal" });
        store.Pages.Add(new FakePage(4, PageType.Tool));
        store.Pages.Add(new FakePage(5, PageType.Container) { CohortNumber = 0 });
        store.Pages.Add(new FakePage(6, PageType.Item) { CohortNumber = 90, GameSlug = "mtg" });

        await RunToCompletionAsync(CreateJob(), 1000);

        Assert.Equal(
            ["static-1", "learn-1", "static-1", "cs2-tools-1", "cs2-cases-cohort-00-1", "mtg-items-cohort-90-1"],
            store.Pages.Select(page => page.SitemapFileName));
    }

    [Fact]
    public async Task OnlyIndexablePagesAreNamed()
    {
        store.Pages.Add(new FakePage(1, PageType.Item) { State = IndexState.Hidden });
        store.Pages.Add(new FakePage(2, PageType.Item) { State = IndexState.NoIndex });
        store.Pages.Add(new FakePage(3, PageType.Item));

        await RunToCompletionAsync(CreateJob(), 1000);

        Assert.Equal([null, null, "cs2-items-1"], store.Pages.Select(page => page.SitemapFileName));
    }

    [Fact]
    public async Task APageWithoutTheGameItsSectionNeedsStaysUnnamedAndIsCountedAsFailed()
    {
        store.Pages.Add(new FakePage(1, PageType.Item) { GameSlug = null });
        store.Pages.Add(new FakePage(2, PageType.Item));

        var result = await RunToCompletionAsync(CreateJob(), 1000);

        Assert.Null(store.Pages[0].SitemapFileName);
        Assert.Equal("cs2-items-1", store.Pages[1].SitemapFileName);
        Assert.Equal(1, result.FailedCount);
    }

    [Fact]
    public async Task ARunThatFillsAPartialPartContinuesItAfterARestart()
    {
        AddPages(3, PageType.Item, cohortNumber: 1);
        await RunToCompletionAsync(CreateJob(maximumUrlsPerFile: 4), 1000);
        store.Pages.Add(new FakePage(60, PageType.Item) { CohortNumber = 1 });
        store.Pages.Add(new FakePage(61, PageType.Item) { CohortNumber = 1 });

        await RunToCompletionAsync(CreateJob(maximumUrlsPerFile: 4), 1000);

        Assert.Equal("cs2-items-cohort-01-1", store.Pages[3].SitemapFileName);
        Assert.Equal("cs2-items-cohort-01-2", store.Pages[4].SitemapFileName);
    }

    [Fact]
    public async Task ASecondRunNamesNothingAndWritesNoTag()
    {
        AddPages(5, PageType.Item, cohortNumber: 1);
        await RunToCompletionAsync(CreateJob(), 1000);
        writer.Writes.Clear();

        var second = await RunToCompletionAsync(CreateJob(), 1000);

        Assert.Equal(0, second.ProcessedCount);
        Assert.Empty(writer.Writes);
    }

    [Fact]
    public async Task NamingPagesWritesTheSitemapTagWithPurgesEdgeTrueOnce()
    {
        AddPages(5, PageType.Item, cohortNumber: 1);

        await RunToCompletionAsync(CreateJob(), 1000);

        var write = Assert.Single(writer.Writes);
        Assert.Equal([CacheTags.Sitemap], write.Tags);
        Assert.True(write.PurgesEdge);
    }

    [Fact]
    public async Task AChangedDailyValueMovesTheModifiedTimeToMidnightOfTodayOnlyOncePerDay()
    {
        AddPages(3, PageType.Item, cohortNumber: 1);
        store.PagesWithChangedDailyValue.Add(2);
        var midnight = new DateTime(2027, 1, 1, 0, 0, 0, DateTimeKind.Utc);
        var oldValue = store.Pages[0].ContentChangedAtUtc;

        await RunToCompletionAsync(CreateJob(), 1000);
        clock.Advance(TimeSpan.FromHours(3));
        await RunToCompletionAsync(CreateJob(), 1000, runStartedAtUtc: Now.AddHours(3));

        Assert.Equal(oldValue, store.Pages[0].ContentChangedAtUtc);
        Assert.Equal(midnight, store.Pages[1].ContentChangedAtUtc);
        Assert.Equal(oldValue, store.Pages[2].ContentChangedAtUtc);
        Assert.All(store.PriceChangeCalls, call => Assert.Equal((new DateOnly(2026, 12, 31), new DateOnly(2026, 12, 30), midnight), call));
    }

    [Fact]
    public async Task AnUnchangedDailyValueLeavesTheModifiedTimeAndOtherPageTypesAreNotTouched()
    {
        AddPages(1, PageType.Item, cohortNumber: 1);
        store.Pages.Add(new FakePage(20, PageType.Collection) { CohortNumber = 1 });
        store.PagesWithChangedDailyValue.Add(20);
        var oldValue = store.Pages[0].ContentChangedAtUtc;

        var result = await RunToCompletionAsync(CreateJob(), 1000);

        Assert.Equal(oldValue, store.Pages[0].ContentChangedAtUtc);
        Assert.Equal(oldValue, store.Pages[1].ContentChangedAtUtc);
        Assert.Equal(2, result.ProcessedCount);
    }

    [Fact]
    public async Task AStepStopsAtTheDeadlineAndTheNextStepResumesAfterTheLastPage()
    {
        AddPages(10, PageType.Item, cohortNumber: 1);
        var job = CreateJob(batchSize: 3);

        var first = await job.RunStepAsync(Context(deadlineUtc: Now, savedState: null), CancellationToken.None);

        Assert.False(first.IsComplete);
        Assert.Equal(3, store.Pages.Count(page => page.SitemapFileName is not null));
        Assert.Single(writer.Writes);

        var second = await job.RunStepAsync(Context(deadlineUtc: Now.AddSeconds(45), savedState: first.SavedState), CancellationToken.None);

        Assert.True(second.IsComplete);
        Assert.All(store.Pages, page => Assert.Equal("cs2-items-cohort-01-1", page.SitemapFileName));
    }

    [Fact]
    public async Task AStepThatEndsInThePriceChangePartResumesThereAndDoesNotNamePagesAgain()
    {
        AddPages(4, PageType.Item, cohortNumber: 1);
        store.PagesWithChangedDailyValue.Add(4);
        var job = CreateJob(batchSize: 2);
        var result = await job.RunStepAsync(Context(deadlineUtc: Now, savedState: null), CancellationToken.None);
        while (!result.IsComplete && !(result.SavedState ?? string.Empty).Contains("\"Phase\":1", StringComparison.Ordinal))
        {
            result = await job.RunStepAsync(Context(deadlineUtc: Now, savedState: result.SavedState), CancellationToken.None);
        }

        var readsBefore = store.ReadCallCount;
        var final = await job.RunStepAsync(Context(deadlineUtc: Now.AddSeconds(45), savedState: result.SavedState), CancellationToken.None);

        Assert.True(final.IsComplete);
        Assert.Equal(readsBefore, store.ReadCallCount);
        Assert.Equal(new DateTime(2027, 1, 1, 0, 0, 0, DateTimeKind.Utc), store.Pages[3].ContentChangedAtUtc);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("not json")]
    [InlineData("{\"Phase\":7,\"LastIdentifier\":3}")]
    [InlineData("{\"Phase\":0,\"LastIdentifier\":-1}")]
    public void UnreadableSavedStateStartsTheRunAgain(string? savedState)
    {
        Assert.Equal(SitemapAssignmentJobState.Start, SitemapAssignmentJobState.Parse(savedState));
    }

    [Fact]
    public void SavedStateRoundTrips()
    {
        var state = new SitemapAssignmentJobState(SitemapAssignmentPhase.MarkPriceChanges, 42);

        Assert.Equal(state, SitemapAssignmentJobState.Parse(state.Serialize()));
    }

    private void AddPages(int count, PageType pageType, short? cohortNumber)
    {
        var start = store.Pages.Count;
        for (var offset = 1; offset <= count; offset++)
        {
            store.Pages.Add(new FakePage(start + offset, pageType) { CohortNumber = cohortNumber });
        }
    }

    private Job CreateJob(int? maximumUrlsPerFile = null, int? batchSize = null) =>
        new(
            store,
            Options.Create(SitemapAssignmentTestSupport.LoadOptions(maximumUrlsPerFile, batchSize)),
            writer,
            clock,
            NullLogger<Job>.Instance);

    private static JobStepContext Context(DateTime deadlineUtc, string? savedState, DateTime? runStartedAtUtc = null) =>
        new(1, runStartedAtUtc ?? Now, deadlineUtc, runStartedAtUtc ?? Now, null, savedState);

    private static async Task<JobStepResult> RunToCompletionAsync(Job job, int maximumSteps, DateTime? runStartedAtUtc = null)
    {
        var started = runStartedAtUtc ?? Now;
        var processed = 0;
        var failed = 0;
        string? savedState = null;
        JobStepResult result;
        var steps = 0;
        do
        {
            result = await job.RunStepAsync(Context(started.AddSeconds(45), savedState, runStartedAtUtc), CancellationToken.None);
            processed += result.ProcessedCount;
            failed += result.FailedCount;
            savedState = result.SavedState;
            steps++;
        }
        while (!result.IsComplete && steps < maximumSteps);

        Assert.True(result.IsComplete, result.Summary);
        return result with { ProcessedCount = processed, FailedCount = failed };
    }
}
