using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using VirtualEconomyIndex.Data.Writers;
using VirtualEconomyIndex.Worker.Scheduling;

namespace VirtualEconomyIndex.Worker.Jobs.PathOfExileHistoryImportJob;

public static class PathOfExileHistoryImportJobServiceCollectionExtensions
{
    /// <summary>Registers <see cref="PathOfExileHistoryImportJob"/> and its options. The exchange client registers itself with the connector.</summary>
    public static IServiceCollection AddPathOfExileHistoryImportJob(this IServiceCollection services, IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);

        services
            .AddOptions<PathOfExileHistoryImportJobOptions>()
            .Bind(configuration.GetSection(PathOfExileHistoryImportJobOptions.SectionName))
            .ValidateDataAnnotations()
            .ValidateOnStart();
        services.TryAddSingleton(TimeProvider.System);
        services.AddSourceHistoryWriter(configuration);
        services.AddBackgroundJob<PathOfExileHistoryImportJob>();
        return services;
    }
}
