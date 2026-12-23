using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using VirtualEconomyIndex.Worker.Scheduling;

namespace VirtualEconomyIndex.Worker.Jobs.CollectedHistoryLoadJob;

public static class CollectedHistoryLoadJobServiceCollectionExtensions
{
    /// <summary>
    /// Registers <see cref="CollectedHistoryLoadJob"/> with its store and binds <c>CollectedHistory</c>. The schedule is
    /// <c>Jobs:CollectedHistoryLoadJob</c>. The calculation of the graphs comes from the registration of <c>HistoryBackcastJob</c>.
    /// </summary>
    public static IServiceCollection AddCollectedHistoryLoadJob(this IServiceCollection services, IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);

        services
            .AddOptions<CollectedHistoryLoadJobOptions>()
            .Bind(configuration.GetSection(CollectedHistoryLoadJobOptions.SectionName))
            .ValidateDataAnnotations()
            .ValidateOnStart();
        services.TryAddSingleton(TimeProvider.System);
        services.TryAddScoped<CollectedHistoryStore>();
        services.AddBackgroundJob<CollectedHistoryLoadJob>();
        return services;
    }
}
