using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using VirtualEconomyIndex.Data.Fees;
using VirtualEconomyIndex.Worker.CacheInvalidation;
using VirtualEconomyIndex.Worker.Jobs.IndexStateEvaluationJob.Rules;
using VirtualEconomyIndex.Worker.Jobs.IndexStateEvaluationJob.Steps;
using VirtualEconomyIndex.Worker.Scheduling;

namespace VirtualEconomyIndex.Worker.Jobs.IndexStateEvaluationJob;

public static class IndexStateEvaluationJobServiceCollectionExtensions
{
    /// <summary>
    /// Registers <see cref="IndexStateEvaluationJob"/>, its three steps (100 page rows, 200 data quality, 900 states), the nine
    /// data-quality rules of this task (scoped, as later tasks register theirs) and binds <c>IndexationGate</c>. The schedule is
    /// <c>Jobs:IndexStateEvaluationJob</c>. The shared thresholds come from <c>Freshness:StaleAfterMinutes</c>,
    /// <c>LinkGraph:MinimumInboundLinks</c>, <c>Pruning:FailedDataQualityDays</c> and <c>IndexationGate:FirstInboundLinkCohort</c>.
    /// </summary>
    public static IServiceCollection AddIndexStateEvaluationJob(this IServiceCollection services, IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);

        services
            .AddOptions<IndexStateEvaluationJobOptions>()
            .Bind(configuration.GetSection(IndexStateEvaluationJobOptions.SectionName))
            .ValidateDataAnnotations()
            .ValidateOnStart();

        services.TryAddSingleton(new IndexStateEvaluationSharedThresholds(
            configuration.GetValue("Freshness:StaleAfterMinutes", 360),
            configuration.GetValue("LinkGraph:MinimumInboundLinks", 5),
            configuration.GetValue("Pruning:FailedDataQualityDays", 14),
            configuration.GetValue("IndexationGate:FirstInboundLinkCohort", 2)));
        services.TryAddSingleton(TimeProvider.System);
        services.AddCacheInvalidationEventWriter();
        services.AddMarketplaceFees();

        services.AddScoped<IPageDataQualityRule, ItemDataQualityRule>();
        services.AddScoped<IPageDataQualityRule, VariantDataQualityRule>();
        services.AddScoped<IPageDataQualityRule, ContainerDataQualityRule>();
        services.AddScoped<IPageDataQualityRule, CollectionDataQualityRule>();
        services.AddScoped<IPageDataQualityRule, ItemListDataQualityRule>();
        services.AddScoped<IPageDataQualityRule, MarketplaceDataQualityRule>();
        services.AddScoped<IPageDataQualityRule, MarketplaceComparisonDataQualityRule>();
        services.AddScoped<IPageDataQualityRule, IndexDataQualityRule>();
        services.AddScoped<IPageDataQualityRule, MoversDataQualityRule>();

        services.AddScoped<IIndexStateEvaluationStep, PageRowsStep>();
        services.AddScoped<IIndexStateEvaluationStep, DataQualityStep>();
        services.AddScoped<IIndexStateEvaluationStep, StateStep>();

        services.AddBackgroundJob<IndexStateEvaluationJob>();
        return services;
    }
}
