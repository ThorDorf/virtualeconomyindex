using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using VirtualEconomyIndex.Worker.Scheduling;

namespace VirtualEconomyIndex.Worker.Jobs.HistoryBackcastJob;

public static class HistoryBackcastJobServiceCollectionExtensions
{
    /// <summary>
    /// Registers <see cref="HistoryBackcastJob"/> with its store and binds <c>HistoryBackcast</c>. The schedule is
    /// <c>Jobs:HistoryBackcastJob</c>.
    /// </summary>
    public static IServiceCollection AddHistoryBackcastJob(this IServiceCollection services, IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);

        services
            .AddOptions<HistoryBackcastJobOptions>()
            .Bind(configuration.GetSection(HistoryBackcastJobOptions.SectionName))
            .ValidateDataAnnotations()
            .ValidateOnStart();
        services.TryAddSingleton(TimeProvider.System);
        services.TryAddScoped<IHistoryBackcastStore, HistoryBackcastStore>();
        services.TryAddScoped<HistoryBackcastCalculator>();
        services.AddBackgroundJob<HistoryBackcastJob>();
        return services;
    }
}
