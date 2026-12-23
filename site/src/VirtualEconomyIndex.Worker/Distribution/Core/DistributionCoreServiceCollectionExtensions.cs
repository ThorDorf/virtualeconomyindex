using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace VirtualEconomyIndex.Worker.Distribution.Core;

public static class DistributionCoreServiceCollectionExtensions
{
    public static IServiceCollection AddDistributionCore(this IServiceCollection services, IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);

        services
            .AddOptions<DistributionOptions>()
            .Bind(configuration.GetSection(DistributionOptions.SectionName))
            .ValidateDataAnnotations()
            .ValidateOnStart();
        services.TryAddSingleton(TimeProvider.System);
        services.TryAddSingleton<DistributionImageStore>();
        services.TryAddScoped<IDistributionPostStore, DistributionPostStore>();
        services.TryAddScoped<IDistributionPostPlanner, DistributionPostPlanner>();
        return services;
    }
}
