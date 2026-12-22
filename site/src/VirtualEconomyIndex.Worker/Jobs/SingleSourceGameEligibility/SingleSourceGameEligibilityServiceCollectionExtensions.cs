using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using VirtualEconomyIndex.Worker.Jobs.IndexStateEvaluationJob;

namespace VirtualEconomyIndex.Worker.Jobs.SingleSourceGameEligibility;

public static class SingleSourceGameEligibilityServiceCollectionExtensions
{
    /// <summary>
    /// Registers <see cref="SingleSourceGameEligibilityStep"/> (order 250 of <c>IndexStateEvaluationJob</c>). The other keys of
    /// <c>IndexationGate</c> and the shared thresholds come from the services of <c>AddIndexStateEvaluationJob</c>.
    /// </summary>
    public static IServiceCollection AddSingleSourceGameEligibility(this IServiceCollection services, IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);

        services
            .AddOptions<SingleSourceGameEligibilityOptions>()
            .Bind(configuration.GetSection(SingleSourceGameEligibilityOptions.SectionName))
            .ValidateDataAnnotations()
            .ValidateOnStart();
        services.AddScoped<IIndexStateEvaluationStep, SingleSourceGameEligibilityStep>();
        return services;
    }
}
