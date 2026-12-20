using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Time.Testing;
using VirtualEconomyIndex.Data.Composition;
using VirtualEconomyIndex.Worker.Jobs.IndexCalculationJob;
using VirtualEconomyIndex.Worker.Jobs.IndexCalculationJob.Contracts;
using VirtualEconomyIndex.Worker.Scheduling;
using Job = VirtualEconomyIndex.Worker.Jobs.IndexCalculationJob.IndexCalculationJob;

namespace VirtualEconomyIndex.Worker.Tests.Jobs.IndexCalculationJob;

/// <summary>The job shape, fragment and registration of <c>IndexCalculationJob</c> (ING-035, rule 3).</summary>
public sealed class IndexCalculationJobTests
{
    private static readonly DateTime Now = new(2027, 1, 1, 12, 0, 30, DateTimeKind.Utc);

    [Fact]
    public async Task A_step_calls_the_runner_with_the_current_time_and_completes_with_its_counts()
    {
        var summary = new IndexCalculationSummary(
            new DateTime(2027, 1, 1, 12, 0, 0, DateTimeKind.Utc),
            [
                new IndexCalculationOutcome(1, "cs2-100", IndexCalculationOutcomeKind.Published, 1042.37m, 100m, 100),
                new IndexCalculationOutcome(2, "cs2-case-index", IndexCalculationOutcomeKind.CoverageTooLow, null, 85m, 30),
                new IndexCalculationOutcome(3, "cs2-market-capitalisation", IndexCalculationOutcomeKind.Skipped, null, null, 0),
            ]);
        var runner = new FakeIndexCalculationRunner(summary);
        var job = new Job(runner, new FakeTimeProvider(Now), NullLogger<Job>.Instance);

        var result = await job.RunStepAsync(new JobStepContext(1, Now, Now.AddSeconds(45), Now, null, null), CancellationToken.None);

        Assert.Equal([Now], runner.Calls);
        Assert.True(result.IsComplete);
        Assert.Equal(1, result.ProcessedCount);
        Assert.Equal(0, result.FailedCount);
        Assert.Equal(
            "Hour 2027-01-01 12:00: 1 published, 1 not published, 1 skipped. cs2-100 Published 1042.37 coverage 100%; cs2-case-index CoverageTooLow coverage 85%; cs2-market-capitalisation Skipped",
            result.Summary);
        Assert.Equal("IndexCalculationJob", job.Name);
    }

    [Fact]
    public async Task A_failure_of_the_runner_is_thrown()
    {
        var job = new Job(new ThrowingRunner(), new FakeTimeProvider(Now), NullLogger<Job>.Instance);

        await Assert.ThrowsAsync<InvalidOperationException>(() => job.RunStepAsync(new JobStepContext(1, Now, Now.AddSeconds(45), Now, null, null), CancellationToken.None));
    }

    [Fact]
    public void The_fragment_runs_the_job_hourly_with_the_documented_thresholds()
    {
        var configuration = new ConfigurationBuilder()
            .AddJsonFile(Path.Combine(AppContext.BaseDirectory, "Configuration", "Worker.IndexCalculationJob.json"), optional: false)
            .Build();

        var schedule = JobScheduleReader.Read(configuration, "IndexCalculationJob");
        Assert.True(schedule.Enabled);
        Assert.Equal(3600, schedule.IntervalSeconds);
        Assert.Null(configuration["Jobs:IndexCalculationJob:DailyAtUtc"]);
        var options = configuration.GetSection(IndexCalculationJobOptions.SectionName).Get<IndexCalculationJobOptions>()!;
        Assert.Equal(90, options.MinimumCoveragePercent);
        Assert.Equal(2, options.DecimalPlaces);
        Assert.Equal(7, options.MaximumCarryForwardDays);
    }

    [Fact]
    public void The_runner_and_the_contracts_are_public()
    {
        Assert.True(typeof(IIndexCalculationRunner).IsPublic);
        Assert.True(typeof(IndexCalculationRunner).IsPublic);
        Assert.True(typeof(IIndexSelectionRule).IsPublic);
        Assert.True(typeof(IIndexDirectValueProvider).IsPublic);
        Assert.True(typeof(IndexDefinitionOptions).IsPublic);
        Assert.True(typeof(IndexCandidate).IsPublic);
    }

    [Fact]
    public void The_module_registers_the_job_and_the_scoped_runner()
    {
        var services = new ServiceCollection();

        new IndexCalculationJobModule().Register(services, new ConfigurationBuilder().Build(), new TestHostEnvironment());

        Assert.Contains(services, descriptor => descriptor.ServiceType == typeof(IBackgroundJob) && descriptor.Lifetime == ServiceLifetime.Scoped);
        Assert.Contains(services, descriptor => descriptor.ServiceType == typeof(IIndexCalculationRunner) && descriptor.Lifetime == ServiceLifetime.Scoped);
        Assert.IsAssignableFrom<IFeatureModule>(new IndexCalculationJobModule());
    }

    [Fact]
    public void A_definition_binds_the_keys_of_architecture_section_8()
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Indexes:Definitions:cs2-100:Name"] = "VEI CS2 100",
                ["Indexes:Definitions:cs2-100:GameSlug"] = "cs2",
                ["Indexes:Definitions:cs2-100:SelectionRule"] = "VeiCs2100",
                ["Indexes:Definitions:cs2-100:ConstituentCount"] = "100",
                ["Indexes:Definitions:cs2-100:Weighting"] = "CapitalisationWeightedCapped",
                ["Indexes:Definitions:cs2-100:RebalanceDayOfMonth"] = "1",
                ["Indexes:Definitions:cs2-100:BaseValue"] = "1000",
                ["Indexes:Definitions:cs2-100:BaseDateUtc"] = string.Empty,
                ["Indexes:Definitions:cs2-100:Rule:MinimumMarketplaces"] = "3",
                ["Indexes:Definitions:cap:Weighting"] = "directvalue",
            })
            .Build();

        var definition = IndexDefinitionOptions.Read(configuration, "cs2-100")!;

        Assert.Equal("cs2-100", definition.Slug);
        Assert.Equal("VEI CS2 100", definition.Name);
        Assert.Equal("cs2", definition.GameSlug);
        Assert.Equal("VeiCs2100", definition.SelectionRule);
        Assert.Equal(100, definition.ConstituentCount);
        Assert.Equal("CapitalisationWeightedCapped", definition.Weighting);
        Assert.Equal(1, definition.RebalanceDayOfMonth);
        Assert.Equal(1000m, definition.BaseValue);
        Assert.True(string.IsNullOrEmpty(definition.BaseDateUtc));
        Assert.False(definition.IsDirectValue);
        Assert.True(IndexDefinitionOptions.Read(configuration, "cap")!.IsDirectValue);
        Assert.Null(IndexDefinitionOptions.Read(configuration, "absent"));
        Assert.Equal("Indexes:Definitions:cs2-100", IndexDefinitionOptions.SectionPath("cs2-100"));
    }

    private sealed class ThrowingRunner : IIndexCalculationRunner
    {
        public Task<IndexCalculationSummary> CalculateAsync(DateTime asOfUtc, CancellationToken cancellationToken) =>
            throw new InvalidOperationException("The database is unavailable.");
    }

    private sealed class TestHostEnvironment : IHostEnvironment
    {
        public string EnvironmentName { get; set; } = Environments.Development;

        public string ApplicationName { get; set; } = "Test";

        public string ContentRootPath { get; set; } = AppContext.BaseDirectory;

        public Microsoft.Extensions.FileProviders.IFileProvider ContentRootFileProvider { get; set; } = null!;
    }
}
