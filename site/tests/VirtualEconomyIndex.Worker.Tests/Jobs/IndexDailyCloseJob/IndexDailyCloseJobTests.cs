using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.FileProviders;
using Microsoft.Extensions.Hosting;
using VirtualEconomyIndex.Worker.Jobs.IndexDailyCloseJob;
using VirtualEconomyIndex.Worker.Scheduling;

namespace VirtualEconomyIndex.Worker.Tests.Jobs.IndexDailyCloseJob;

/// <summary>The rules, fragment and registration of <c>IndexDailyCloseJob</c> (ING-036).</summary>
public sealed class IndexDailyCloseJobTests
{
    private static readonly DateOnly Day = new(2026, 12, 31);
    private static readonly IndexDailyCloseJobOptions Gate = new();

    [Fact]
    public void A_close_of_the_day_is_fresh()
    {
        var price = IndexDailyCloseRules.ToConstituentPrice(new ConstituentCloseRow(7, Day, 2m, 0.5m, 1, 10m, Day), Day);

        Assert.Equal(10m, price.Price);
        Assert.True(price.IsFresh);
        Assert.Equal(0, price.DaysSinceLastPrice);
    }

    [Fact]
    public void An_older_close_is_carried_with_its_age_and_no_close_gives_no_price()
    {
        var carried = IndexDailyCloseRules.ToConstituentPrice(new ConstituentCloseRow(7, Day, 2m, 0.5m, 1, 10m, Day.AddDays(-3)), Day);
        var missing = IndexDailyCloseRules.ToConstituentPrice(new ConstituentCloseRow(7, Day, 2m, 0.5m, 1, null, null), Day);

        Assert.Equal(10m, carried.Price);
        Assert.False(carried.IsFresh);
        Assert.Equal(3, carried.DaysSinceLastPrice);
        Assert.Null(missing.Price);
        Assert.False(missing.IsFresh);
    }

    [Theory]
    [InlineData(100, 3, 1000, true)]   // change 0 %
    [InlineData(100, 3, 925.93, true)] // change +7.9999 %
    [InlineData(100, 3, 917.43, false)] // change +9.0001 %
    [InlineData(89.99, 3, 1000, false)]
    [InlineData(100, 2, 1000, false)]
    public void The_gate_needs_coverage_live_marketplaces_and_a_small_change(double coverage, int marketplaces, double previous, bool expected)
    {
        var (passed, _) = IndexDailyCloseRules.EvaluateGate(1000m, (decimal)coverage, marketplaces, (decimal)previous, Gate);

        Assert.Equal(expected, passed);
    }

    [Theory]
    [InlineData(1, true)]
    [InlineData(0, false)]
    public void A_game_with_one_official_exchange_needs_only_that_one(int marketplaces, bool expected) =>
        Assert.Equal(expected, IndexDailyCloseRules.EvaluateGate(1000m, 100m, marketplaces, 1000m, Gate, isInGameExchange: true).Passed);

    [Fact]
    public void The_change_is_against_the_previous_final_close_and_none_passes()
    {
        var (passed, change) = IndexDailyCloseRules.EvaluateGate(1090m, 100m, 3, 1000m, Gate);
        var (firstPassed, firstChange) = IndexDailyCloseRules.EvaluateGate(1090m, 100m, 3, null, Gate);

        Assert.False(passed);
        Assert.Equal(9m, change);
        Assert.True(firstPassed);
        Assert.Null(firstChange);
    }

    [Theory]
    [InlineData(1120, 1115.0, 100, 3, true)]
    [InlineData(1120, 1115.0, 89.99, 3, false)]
    [InlineData(1120, 1115.0, 100, 2, false)]
    [InlineData(1300, 1115.0, 100, 3, false)]
    [InlineData(1120, null, 100, 3, false)]
    public void A_larger_move_is_confirmed_by_two_agreeing_closes_before_it(double twoDaysBefore, double? dayBefore, double coverage, int marketplaces, bool expected)
    {
        var day = new DateOnly(2026, 12, 31);
        List<ProvisionalDailyClose> earlier = [new(day.AddDays(-2), (decimal)twoDaysBefore, 100m)];
        if (dayBefore is { } value)
        {
            earlier.Add(new(day.AddDays(-1), (decimal)value, 100m));
        }

        Assert.Equal(expected, IndexDailyCloseRules.IsConfirmedMove(1118m, day, (decimal)coverage, marketplaces, earlier, Gate));
    }

    [Fact]
    public void Equal_weighting_gives_equal_weights_and_another_weighting_is_capped_proportional()
    {
        var equal = IndexDailyCloseRules.Weights("Equal", [5m, 3m, 2m], 40m);
        var capped = IndexDailyCloseRules.Weights("CapitalisationWeightedCapped", [8m, 1m, 1m], 50m);
        var uncapped = IndexDailyCloseRules.Weights("CapitalisationWeightedCapped", [8m, 1m, 1m], null);

        Assert.Equal(3, equal.Count);
        Assert.Equal(1m, equal.Sum());
        Assert.All(equal, weight => Assert.InRange(weight, 0.3333333333m, 0.3333333334m));
        Assert.Equal(1m, capped.Sum());
        Assert.Equal(0.5m, capped[0]);
        Assert.Equal(capped[1], capped[2]);
        Assert.Equal(0.8m, uncapped[0]);
    }

    [Fact]
    public void The_fragment_runs_the_job_every_30_minutes_from_00_10_to_06_00_with_the_documented_gate()
    {
        var configuration = new ConfigurationBuilder()
            .AddJsonFile(Path.Combine(AppContext.BaseDirectory, "Configuration", "Worker.IndexDailyCloseJob.json"), optional: false)
            .Build();

        var schedule = JobScheduleReader.Read(configuration, "IndexDailyCloseJob");
        Assert.True(schedule.Enabled);
        Assert.Equal(1800, schedule.IntervalSeconds);
        Assert.Null(configuration["Jobs:IndexDailyCloseJob:DailyAtUtc"]);
        var window = configuration.GetSection(IndexDailyCloseWindowOptions.SectionName).Get<IndexDailyCloseWindowOptions>()!;
        Assert.Equal(new TimeOnly(0, 10), window.RetryFromUtc);
        Assert.Equal(new TimeOnly(6, 0), window.RetryUntilUtc);
        var options = configuration.GetSection(IndexDailyCloseJobOptions.SectionName).Get<IndexDailyCloseJobOptions>()!;
        Assert.Equal(90m, options.MinimumPricedConstituentPercent);
        Assert.Equal(3, options.MinimumLiveMarketplaces);
        Assert.Equal(8m, options.MaximumAbsoluteDailyChangePercent);
        Assert.Equal(2, options.ConfirmingCloses);
    }

    [Fact]
    public void The_module_registers_the_job_and_the_scoped_calculator()
    {
        var services = new ServiceCollection();

        new IndexDailyCloseJobModule().Register(services, new ConfigurationBuilder().Build(), new TestHostEnvironment());

        Assert.Contains(services, descriptor => descriptor.ServiceType == typeof(IBackgroundJob) && descriptor.Lifetime == ServiceLifetime.Scoped);
        Assert.Contains(services, descriptor => descriptor.ServiceType == typeof(IndexDailyCloseCalculator) && descriptor.Lifetime == ServiceLifetime.Scoped);
        Assert.True(typeof(IndexDailyCloseCalculator).IsPublic);
    }

    private sealed class TestHostEnvironment : IHostEnvironment
    {
        public string EnvironmentName { get; set; } = "Testing";

        public string ApplicationName { get; set; } = "VirtualEconomyIndex.Worker.Tests";

        public string ContentRootPath { get; set; } = AppContext.BaseDirectory;

        public IFileProvider ContentRootFileProvider { get; set; } = new NullFileProvider();
    }
}
