using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Domain.Site;
using VirtualEconomyIndex.Worker.Jobs.IndexStateEvaluationJobCohortRelease;

namespace VirtualEconomyIndex.Worker.Tests.Jobs.IndexStateEvaluationJobCohortRelease;

public sealed class CohortReleaseStepTests
{
    internal static IConfigurationRoot LoadFragment() =>
        new ConfigurationBuilder()
            .AddJsonFile(Path.Combine(AppContext.BaseDirectory, "Configuration", "Worker.IndexStateCohortRelease.json"), optional: false)
            .Build();

    [Fact]
    public void TheFragmentHoldsTheValuesOfTheTask()
    {
        using var provider = new ServiceCollection().AddCohortRelease(LoadFragment()).BuildServiceProvider();

        var options = provider.GetRequiredService<IOptions<CohortReleaseOptions>>().Value;

        Assert.True(options.OpenFirstCohort);
        Assert.False(options.Cohorts.RequireIndexationThreshold);
        Assert.Equal(60, options.MaximumReleaseDayPages);
        Assert.Equal(30, options.ReleaseDayWindowDays);
        Assert.Equal(4, options.FirstVariantCohort);
        Assert.Equal(3, options.MinimumAgreeingMarketplaces);
        Assert.Equal(500m, options.VariantMinimumMedianPrice);
        Assert.Equal(500, options.CohortFillBatchSize);
        var quotas = Assert.Single(options.CohortQuotas);
        Assert.Equal(1, quotas.Key);
        Assert.Equal(
            new Dictionary<PageType, int> { [PageType.Container] = 40, [PageType.Collection] = 20, [PageType.Marketplace] = 8, [PageType.MarketplaceComparison] = 0 },
            quotas.Value);
    }

    [Fact]
    public void PagesAboveTheQuotaOfTheirTypeAreLeftOutAndTheOrderIsKept()
    {
        CandidatePage[] candidates =
        [
            new(5, PageType.Container),
            new(3, PageType.Container),
            new(9, PageType.ItemList),
            new(1, PageType.Container),
            new(2, PageType.Item),
        ];

        var accepted = CohortReleaseStep.ApplyQuotas(candidates, new Dictionary<PageType, int> { [PageType.Container] = 2 });

        Assert.Equal([5, 3, 9, 2], accepted.Select(page => page.Identifier));
    }
}
