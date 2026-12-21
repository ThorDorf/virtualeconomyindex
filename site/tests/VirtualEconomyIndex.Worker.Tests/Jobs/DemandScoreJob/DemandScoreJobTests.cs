using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.Time.Testing;
using VirtualEconomyIndex.Worker.Jobs.DemandScoreJob;
using VirtualEconomyIndex.Worker.Scheduling;
using Job = VirtualEconomyIndex.Worker.Jobs.DemandScoreJob.DemandScoreJob;

namespace VirtualEconomyIndex.Worker.Tests.Jobs.DemandScoreJob;

/// <summary>The steps of <c>DemandScoreJob</c> against a fake store (ING-041, rule 13).</summary>
public sealed class DemandScoreJobTests
{
    private static readonly DateTime Start = new(2027, 1, 1, 4, 45, 0, DateTimeKind.Utc);

    [Fact]
    public async Task Every_game_is_scored_then_the_pages_of_no_game_get_their_tier()
    {
        var store = new FakeStore([1, 2]);

        var result = await RunAsync(store, new FakeTimeProvider(Start), savedState: null);

        Assert.True(result.IsComplete);
        Assert.Equal([1, 2, null], store.Writes.Select(write => write.Game));
        Assert.Equal(new DateTime(2027, 1, 1, 0, 0, 0, DateTimeKind.Utc), store.Writes[0].CalculatedAtUtc);
        Assert.Equal(1_000_000 * 9, store.Writes[0].FixedPriorities["ItemList"]);
        Assert.DoesNotContain("Item", store.Writes[0].FixedPriorities.Keys);
        Assert.DoesNotContain("Container", store.Writes[0].FixedPriorities.Keys);
    }

    [Fact]
    public async Task When_the_budget_is_spent_the_job_saves_the_next_game_and_resumes_there()
    {
        var store = new FakeStore([1, 2, 3]);
        var clock = new FakeTimeProvider(Start);
        store.AfterRead = () => clock.Advance(TimeSpan.FromMinutes(1));

        var first = await RunAsync(store, clock, savedState: null, deadline: Start.AddSeconds(45));

        Assert.False(first.IsComplete);
        Assert.Equal("G2", first.SavedState);
        Assert.Equal([1], store.Writes.Select(write => write.Game));

        var second = await RunAsync(store, clock, first.SavedState, deadline: clock.GetUtcNow().UtcDateTime.AddHours(1));

        Assert.True(second.IsComplete);
        Assert.Equal([1, 2, 3, null], store.Writes.Select(write => write.Game));
    }

    [Fact]
    public async Task A_saved_state_of_the_game_less_unit_runs_only_that_unit()
    {
        var store = new FakeStore([1, 2]);

        var result = await RunAsync(store, new FakeTimeProvider(Start), savedState: "N");

        Assert.True(result.IsComplete);
        Assert.Equal([null], store.Writes.Select(write => write.Game));
        Assert.Empty(store.Reads);
    }

    [Fact]
    public async Task A_failure_is_thrown_and_nothing_further_is_written()
    {
        var store = new FakeStore([1, 2]) { FailOnRead = 2 };

        await Assert.ThrowsAsync<InvalidOperationException>(() => RunAsync(store, new FakeTimeProvider(Start), savedState: null));

        Assert.Equal([1], store.Writes.Select(write => write.Game));
    }

    [Fact]
    public async Task The_pages_scored_are_counted_in_the_result()
    {
        var store = new FakeStore([1]);

        var result = await RunAsync(store, new FakeTimeProvider(Start), savedState: null);

        // One item (container-less) gives a variant row and an item row.
        Assert.Equal(2, result.ProcessedCount);
        Assert.Contains("2 pages scored", result.Summary, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData(null, null)]
    [InlineData("N", null)]
    [InlineData("G12", 12)]
    [InlineData("Gx", null)]
    public void The_saved_state_is_parsed(string? savedState, int? expected)
    {
        Assert.Equal(expected, Job.ParseSavedState(savedState));
    }

    private static async Task<JobStepResult> RunAsync(FakeStore store, FakeTimeProvider clock, string? savedState, DateTime? deadline = null)
    {
        var job = new Job(store, Options.Create(new DemandScoreJobOptions()), clock, NullLogger<Job>.Instance);
        var now = clock.GetUtcNow().UtcDateTime;
        return await job.RunStepAsync(new JobStepContext(1, now, deadline ?? now.AddSeconds(45), Start, null, savedState), CancellationToken.None);
    }

    private sealed class FakeStore(IReadOnlyList<int> games) : IDemandScoreStore
    {
        public List<int> Reads { get; } = [];

        public List<(int? Game, DateTime CalculatedAtUtc, IReadOnlyList<DemandScoreRow> Rows, IReadOnlyDictionary<string, int> FixedPriorities)> Writes { get; } = [];

        public Action? AfterRead { get; set; }

        public int? FailOnRead { get; init; }

        public Task<IReadOnlyList<int>> GetGameIdentifiersAsync(CancellationToken cancellationToken) => Task.FromResult(games);

        public Task<DemandScoreGameInputs> ReadInputsAsync(int gameIdentifier, DateOnly today, int windowDays, CancellationToken cancellationToken)
        {
            if (FailOnRead == gameIdentifier)
            {
                throw new InvalidOperationException("The database failed.");
            }

            Reads.Add(gameIdentifier);
            AfterRead?.Invoke();
            return Task.FromResult(new DemandScoreGameInputs([new DemandScoreVariantInput(gameIdentifier * 100, gameIdentifier * 10, null, null, null, 1m, 1m, 1m)], false));
        }

        public Task WriteAsync(
            int? gameIdentifier, DateTime calculatedAtUtc, IReadOnlyList<DemandScoreRow> rows, IReadOnlyDictionary<string, int> fixedPriorities, int batchSize, CancellationToken cancellationToken)
        {
            Writes.Add((gameIdentifier, calculatedAtUtc, rows, fixedPriorities));
            return Task.CompletedTask;
        }
    }
}
