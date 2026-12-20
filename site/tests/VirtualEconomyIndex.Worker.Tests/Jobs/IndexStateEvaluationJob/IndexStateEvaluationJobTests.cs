using Microsoft.Extensions.Configuration;
using VirtualEconomyIndex.Worker.Jobs.IndexStateEvaluationJob;
using VirtualEconomyIndex.Worker.Scheduling;

namespace VirtualEconomyIndex.Worker.Tests.Jobs.IndexStateEvaluationJob;

/// <summary>The fragment of <c>IndexStateEvaluationJob</c> (ING-040, rule 3).</summary>
public sealed class IndexStateEvaluationJobTests
{
    [Fact]
    public void The_fragment_runs_the_job_daily_at_five_and_at_once_after_the_first_deploy()
    {
        var configuration = Fragment();

        var schedule = JobScheduleReader.Read(configuration, "IndexStateEvaluationJob");

        Assert.True(schedule.Enabled);
        Assert.Equal(new TimeOnly(5, 0), schedule.DailyAtUtc);
        Assert.Null(schedule.IntervalSeconds);
        Assert.True(schedule.RunAtStartup);
    }

    [Fact]
    public void The_fragment_holds_the_documented_thresholds()
    {
        var options = Fragment().GetSection(IndexStateEvaluationJobOptions.SectionName).Get<IndexStateEvaluationJobOptions>()!;

        Assert.False(options.Paused);
        Assert.Equal((3, 30), (options.Rules.Item.MinimumMarketplaces, options.Rules.Item.MinimumHistoryDays));
        Assert.Equal((3, 30, 25), (options.Rules.Variant.MinimumMarketplaces, options.Rules.Variant.MinimumHistoryDays, options.Rules.Variant.MinimumLiquidityScore));
        Assert.Equal((3, 30, 90), (options.Rules.Container.MinimumMarketplaces, options.Rules.Container.MinimumHistoryDays, options.Rules.Container.MinimumPricedContentPercent));
        Assert.Equal((10, 5), (options.Rules.ItemList.MinimumItemsCategory, options.Rules.ItemList.MinimumItemsWeapon));
        Assert.Equal(70, options.Rules.Collection.MinimumPassingItemPercent);
        Assert.Equal(30, options.Rules.Index.MinimumDailyCloses);
        Assert.Equal(20, options.Rules.Movers.MinimumRows);
        Assert.Equal(2, options.MaximumHistoryGapDays);
        Assert.Equal(30, options.ReleaseHistoryExceptionDays);
    }

    private static IConfiguration Fragment() => new ConfigurationBuilder()
        .AddJsonFile(Path.Combine(AppContext.BaseDirectory, "Configuration", "Worker.IndexStateEvaluationJob.json"), optional: false)
        .Build();
}
