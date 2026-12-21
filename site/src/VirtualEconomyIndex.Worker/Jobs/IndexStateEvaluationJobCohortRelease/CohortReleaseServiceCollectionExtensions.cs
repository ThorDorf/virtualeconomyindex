using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using VirtualEconomyIndex.Worker.Jobs.IndexStateEvaluationJob;

namespace VirtualEconomyIndex.Worker.Jobs.IndexStateEvaluationJobCohortRelease;

public static class CohortReleaseServiceCollectionExtensions
{
    /// <summary>
    /// Adds step 300 to <c>IndexStateEvaluationJob</c> and binds its keys of <c>IndexationGate</c>. The minimum number of inbound
    /// links comes from the job's shared thresholds (<c>LinkGraph:MinimumInboundLinks</c>).
    /// </summary>
    public static IServiceCollection AddCohortRelease(this IServiceCollection services, IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);

        services
            .AddOptions<CohortReleaseOptions>()
            .Bind(configuration.GetSection(CohortReleaseOptions.SectionName))
            .ValidateDataAnnotations()
            .ValidateOnStart();
        services.TryAddScoped<ICohortReleaseStore, CohortReleaseStore>();
        services.AddScoped<IIndexStateEvaluationStep, CohortReleaseStep>();
        return services;
    }
}
