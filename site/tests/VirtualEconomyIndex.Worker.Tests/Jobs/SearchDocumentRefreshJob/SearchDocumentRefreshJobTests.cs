using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Time.Testing;
using VirtualEconomyIndex.Data.Writers;
using VirtualEconomyIndex.Domain.Site;
using RefreshJob = VirtualEconomyIndex.Worker.Jobs.SearchDocumentRefreshJob.SearchDocumentRefreshJob;
using VirtualEconomyIndex.Worker.Scheduling;

namespace VirtualEconomyIndex.Worker.Tests.Jobs.SearchDocumentRefreshJob;

/// <summary>ING-045 rule 13 unit tests with a fake builder: no database, no network.</summary>
public sealed class SearchDocumentRefreshJobTests
{
    private static readonly DateTime Now = new(2027, 1, 1, 4, 30, 0, DateTimeKind.Utc);

    [Fact]
    public async Task EveryDocumentTypeIsRefreshedOnceInEnumOrderAndTheCountsAreSummed()
    {
        var builder = new FakeSearchDocumentBuilder(changedRowsPerCall: 2);
        var job = CreateJob(builder, new FakeTimeProvider(Now));

        var result = await job.RunStepAsync(Context(Now.AddHours(1), savedState: null), CancellationToken.None);

        Assert.True(result.IsComplete);
        Assert.Equal(Enum.GetValues<SearchDocumentType>(), builder.Calls);
        Assert.Equal(16, result.ProcessedCount);
        Assert.Equal(0, result.FailedCount);
    }

    [Fact]
    public async Task ASecondRunWithUnchangedSourcesReportsZeroChangedRows()
    {
        var builder = new FakeSearchDocumentBuilder(changedRowsPerCall: 0);
        var job = CreateJob(builder, new FakeTimeProvider(Now));

        var result = await job.RunStepAsync(Context(Now.AddHours(1), savedState: null), CancellationToken.None);

        Assert.True(result.IsComplete);
        Assert.Equal(0, result.ProcessedCount);
    }

    [Fact]
    public async Task AStepStopsAtTheDeadlineAndTheNextStepResumesAtTheSavedType()
    {
        var builder = new FakeSearchDocumentBuilder(changedRowsPerCall: 1);
        var job = CreateJob(builder, new FakeTimeProvider(Now));

        var first = await job.RunStepAsync(Context(Now, savedState: null), CancellationToken.None);

        Assert.False(first.IsComplete);
        Assert.Equal([SearchDocumentType.Item], builder.Calls);
        Assert.Equal(7, first.RemainingCount);
        Assert.NotNull(first.SavedState);

        var second = await job.RunStepAsync(Context(Now.AddHours(1), first.SavedState), CancellationToken.None);

        Assert.True(second.IsComplete);
        Assert.Equal(Enum.GetValues<SearchDocumentType>(), builder.Calls);
        Assert.Equal(7, second.ProcessedCount);
    }

    [Fact]
    public async Task AFailingTypeThrowsSoTheRunnerRecordsFailureAndTheNextRunRetries()
    {
        var builder = new FakeSearchDocumentBuilder(changedRowsPerCall: 1, failingType: SearchDocumentType.Collection);
        var job = CreateJob(builder, new FakeTimeProvider(Now));

        await Assert.ThrowsAsync<InvalidOperationException>(() => job.RunStepAsync(Context(Now.AddHours(1), savedState: null), CancellationToken.None));

        Assert.Equal([SearchDocumentType.Item, SearchDocumentType.Container, SearchDocumentType.Collection], builder.Calls);
    }

    [Fact]
    public async Task AnUnreadableSavedStateStartsTheRunAgain()
    {
        var builder = new FakeSearchDocumentBuilder(changedRowsPerCall: 1);
        var job = CreateJob(builder, new FakeTimeProvider(Now));

        var result = await job.RunStepAsync(Context(Now.AddHours(1), savedState: "{not json"), CancellationToken.None);

        Assert.True(result.IsComplete);
        Assert.Equal(Enum.GetValues<SearchDocumentType>(), builder.Calls);
    }

    [Fact]
    public async Task AnOutOfRangeSavedStateStartsTheRunAgain()
    {
        var builder = new FakeSearchDocumentBuilder(changedRowsPerCall: 1);
        var job = CreateJob(builder, new FakeTimeProvider(Now));

        var result = await job.RunStepAsync(Context(Now.AddHours(1), savedState: "{\"NextIndex\":99}"), CancellationToken.None);

        Assert.True(result.IsComplete);
        Assert.Equal(Enum.GetValues<SearchDocumentType>(), builder.Calls);
    }

    private static RefreshJob CreateJob(ISearchDocumentBuilder builder, TimeProvider timeProvider)
    {
        return new RefreshJob(builder, timeProvider, NullLogger<RefreshJob>.Instance);
    }

    private static JobStepContext Context(DateTime deadlineUtc, string? savedState)
    {
        return new JobStepContext(1, Now, deadlineUtc, Now, null, savedState);
    }

    private sealed class FakeSearchDocumentBuilder(int changedRowsPerCall, SearchDocumentType? failingType = null) : ISearchDocumentBuilder
    {
        public List<SearchDocumentType> Calls { get; } = [];

        public Task<int> RebuildAsync(SearchDocumentType documentType, CancellationToken cancellationToken)
        {
            Calls.Add(documentType);
            if (documentType == failingType)
            {
                throw new InvalidOperationException("The builder failed for this type.");
            }

            return Task.FromResult(changedRowsPerCall);
        }
    }
}
