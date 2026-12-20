using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using VirtualEconomyIndex.Worker.Scheduling;

namespace VirtualEconomyIndex.Worker.Jobs.ContainerValuationJob;

public static class ContainerValuationJobServiceCollectionExtensions
{
    /// <summary>
    /// Registers <see cref="ContainerValuationJob"/> and its store, and binds <c>ContainerValuation</c>. The schedule is
    /// <c>Jobs:ContainerValuationJob</c>.
    /// </summary>
    public static IServiceCollection AddContainerValuationJob(this IServiceCollection services, IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);

        services
            .AddOptions<ContainerValuationJobOptions>()
            .Bind(configuration.GetSection(ContainerValuationJobOptions.SectionName))
            .ValidateDataAnnotations()
            .ValidateOnStart();

        services.TryAddSingleton(TimeProvider.System);
        services.TryAddScoped<IContainerValuationStore, ContainerValuationStore>();
        services.AddBackgroundJob<ContainerValuationJob>();
        return services;
    }
}
