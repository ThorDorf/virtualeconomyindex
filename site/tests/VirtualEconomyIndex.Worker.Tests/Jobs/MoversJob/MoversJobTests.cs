using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.Time.Testing;
using VirtualEconomyIndex.Domain.Indexes;
using VirtualEconomyIndex.Worker.Jobs.MoversJob;
using VirtualEconomyIndex.Worker.Scheduling;
using Job = VirtualEconomyIndex.Worker.Jobs.MoversJob.MoversJob;

namespace VirtualEconomyIndex.Worker.Tests.Jobs.MoversJob;

/// <summary>The steps of <c>MoversJob</c> on a fake store (ING-032).</summary>
public sealed class MoversJobTests
{
    private static readonly DateTime Now = new(2027, 1, 1, 12, 0, 37, 412, DateTimeKind.Utc);

    [Fact]
    public async Task Every_window_and_direction_of_every_game_is_replaced_with_one_calculation_time_without_fractions_of_a_second()
    {
        var harness = new Harness(games: 2);

        var result = await harness.Job.RunStepAsync(harness.Context(), CancellationToken.None);

        Assert.True(result.IsComplete);
        Assert.Equal(12, harness.Store.Replaced.Count);
        Assert.Equal([1, 2], harness.Store.CandidateReads.Select(game => (int)game));
        Assert.All(harness.Store.Replaced, replaced => Assert.Equal(new DateTime(2027, 1, 1, 12, 0, 37, DateTimeKind.Utc), replaced.CalculatedAtUtc));
        Assert.Equal(
            [MoversWindowKeys.Hours24, MoversWindowKeys.Days7, MoversWindowKeys.Days30],
            harness.Store.Replaced.Where(replaced => replaced.Game == 1).Select(replaced => replaced.Window).Distinct());
        Assert.Contains("2 games", result.Summary, StringComparison.Ordinal);
        Assert.Contains("12 lists", result.Summary, StringComparison.Ordinal);
    }

    [Fact]
    public async Task A_list_without_eligible_rows_is_still_replaced_so_the_old_rows_go()
    {
        var harness = new Harness(games: 1);
        harness.Store.Candidates[1].Clear();

        await harness.Job.RunStepAsync(harness.Context(), CancellationToken.None);

        Assert.Equal(6, harness.Store.Replaced.Count);
        Assert.All(harness.Store.Replaced, replaced => Assert.Empty(replaced.Entries));
    }

    [Fact]
    public async Task Only_the_configured_windows_are_calculated_and_a_repeated_key_counts_once()
    {
        var harness = new Harness(games: 1, new MoversJobOptions { Windows = [MoversWindowKeys.Days7, MoversWindowKeys.Days7] });

        await harness.Job.RunStepAsync(harness.Context(), CancellationToken.None);

        Assert.Equal(2, harness.Store.Replaced.Count);
        Assert.All(harness.Store.Replaced, replaced => Assert.Equal("7-days", replaced.Window));
    }

    [Fact]
    public async Task A_step_stops_at_its_deadline_and_the_next_step_resumes_after_the_last_game()
    {
        var harness = new Harness(games: 3);
        harness.Store.AfterReplace = () => harness.Time.Advance(TimeSpan.FromSeconds(10));

        var first = await harness.Job.RunStepAsync(harness.Context(deadline: Now.AddSeconds(30)), CancellationToken.None);

        Assert.False(first.IsComplete);
        Assert.NotNull(first.SavedState);
        var gamesAfterFirstStep = harness.Store.Replaced.Select(replaced => replaced.Game).Distinct().Count();
        Assert.True(gamesAfterFirstStep is >= 1 and < 3);

        harness.Store.AfterReplace = null;
        var second = await harness.Job.RunStepAsync(harness.Context(first.SavedState), CancellationToken.None);

        Assert.True(second.IsComplete);
        Assert.Equal(18, harness.Store.Replaced.Count);
        Assert.Equal([1, 2, 3], harness.Store.Replaced.Select(replaced => (int)replaced.Game).Distinct());
        Assert.All(harness.Store.Replaced, replaced => Assert.Equal(new DateTime(2027, 1, 1, 12, 0, 37, DateTimeKind.Utc), replaced.CalculatedAtUtc));
        Assert.Contains("3 games", second.Summary, StringComparison.Ordinal);
    }

    [Fact]
    public async Task A_failure_is_thrown_so_the_runner_records_failed()
    {
        var harness = new Harness(games: 1);
        harness.Store.FailAt = (MoversWindowKeys.Days7, MoversDirection.Losers);

        await Assert.ThrowsAsync<InvalidOperationException>(() => harness.Job.RunStepAsync(harness.Context(), CancellationToken.None));
    }

    [Fact]
    public void The_job_is_named_after_its_class()
    {
        Assert.Equal("MoversJob", new Harness(1).Job.Name);
    }

    [Fact]
    public void The_fragment_schedules_the_job_hourly_and_holds_every_movers_key()
    {
        var configuration = new ConfigurationBuilder()
            .AddJsonFile(Path.Combine(AppContext.BaseDirectory, "Configuration", "Worker.MoversJob.json"), optional: false)
            .Build();
        var job = configuration.GetSection("Jobs:MoversJob");

        Assert.Equal("true", job["Enabled"], ignoreCase: true);
        Assert.Equal("3600", job["IntervalSeconds"]);
        Assert.Null(job["DailyAtUtc"]);

        var movers = configuration.GetSection("Movers");
        Assert.Equal(["24-hours", "7-days", "30-days"], movers.GetSection("Windows").GetChildren().Select(child => child.Value));
        Assert.Equal("50", movers["ListSize"]);
        Assert.Equal("1.00", movers["MinimumPrice"]);
        Assert.Equal("3", movers["MinimumMarketplaces"]);
        Assert.Equal("40", movers["MinimumLiquidityScore"]);
    }

    [Fact]
    public void The_fragment_binds_to_the_default_options_and_registers_the_job()
    {
        var configuration = new ConfigurationBuilder()
            .AddJsonFile(Path.Combine(AppContext.BaseDirectory, "Configuration", "Worker.MoversJob.json"), optional: false)
            .Build();
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddSingleton<MySqlConnector.MySqlDataSource>(_ => new MySqlConnector.MySqlDataSourceBuilder("Server=localhost").Build());
        services.AddMoversJob(configuration);
        using var provider = services.BuildServiceProvider();

        var bound = provider.GetRequiredService<IOptions<MoversJobOptions>>().Value;

        Assert.Equal(["24-hours", "7-days", "30-days"], bound.EffectiveWindows);
        Assert.Equal(50, bound.ListSize);
        Assert.Equal(1.00m, bound.MinimumPrice);
        Assert.Equal(3, bound.MinimumMarketplaces);
        Assert.Equal(40, bound.MinimumLiquidityScore);
        using var scope = provider.CreateScope();
        Assert.Contains(scope.ServiceProvider.GetServices<IBackgroundJob>(), job => job is Job);
    }

    [Fact]
    public void An_unknown_window_key_stops_validation()
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?> { ["Movers:Windows:0"] = "1-hour" })
            .Build();
        var services = new ServiceCollection();
        services.AddMoversJob(configuration);
        using var provider = services.BuildServiceProvider();

        var failure = Assert.Throws<OptionsValidationException>(() => provider.GetRequiredService<IOptions<MoversJobOptions>>().Value);

        Assert.Contains("1-hour", failure.Message, StringComparison.Ordinal);
    }

    private sealed class Harness
    {
        public Harness(int games, MoversJobOptions? options = null)
        {
            Time = new FakeTimeProvider(new DateTimeOffset(Now));
            for (short game = 1; game <= games; game++)
            {
                Store.Candidates[game] =
                [
                    new MoversCandidate(game * 10, 10.00m, 3, 50, 5m, 5m, 5m),
                    new MoversCandidate((game * 10) + 1, 20.00m, 4, 60, -5m, -5m, -5m),
                ];
            }

            Job = new Job(Store, Options.Create(options ?? new MoversJobOptions()), Time, NullLogger<Job>.Instance);
        }

        public FakeTimeProvider Time { get; }

        public FakeMoversStore Store { get; } = new();

        public Job Job { get; }

        public DateTime StartedAtUtc { get; } = Now;

        public JobStepContext Context(string? savedState = null, DateTime? deadline = null) =>
            new(1, StartedAtUtc, deadline ?? StartedAtUtc.AddMinutes(10), StartedAtUtc, null, savedState);
    }
}
