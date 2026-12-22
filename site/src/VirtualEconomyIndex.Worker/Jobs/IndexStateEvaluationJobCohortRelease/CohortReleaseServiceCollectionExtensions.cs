using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using VirtualEconomyIndex.Worker.Jobs.IndexStateEvaluationJob;

namespace VirtualEconomyIndex.Worker.Jobs.IndexStateEvaluationJobCohortRelease;

public static class CohortReleaseServiceCollectionExtensions
{
    /// <summary>
    /// Registers <see cref="CohortReleaseStep"/> (order 300 of <c>IndexStateEvaluationJob</c>) and binds its keys of
    /// <c>IndexationGate</c>. <c>IndexationGate:Paused</c> and <c>LinkGraph:MinimumInboundLinks</c> come from the services of
    /// <c>AddIndexStateEvaluationJob</c>.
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
        services.AddScoped<IIndexStateEvaluationStep, CohortReleaseStep>();
        return services;
    }
}
