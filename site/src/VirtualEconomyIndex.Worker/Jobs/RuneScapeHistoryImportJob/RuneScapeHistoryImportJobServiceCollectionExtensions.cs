using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using VirtualEconomyIndex.Data.Writers;
using VirtualEconomyIndex.Worker.Jobs.RuneScape;
using VirtualEconomyIndex.Worker.Scheduling;

namespace VirtualEconomyIndex.Worker.Jobs.RuneScapeHistoryImportJob;

public static class RuneScapeHistoryImportJobServiceCollectionExtensions
{
    /// <summary>Registers one <see cref="RuneScapeHistoryImportJob"/> per game, its store and their options. The item client registers itself with the connector.</summary>
    public static IServiceCollection AddRuneScapeHistoryImportJob(this IServiceCollection services, IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);

        foreach (var gameName in RuneScapeGames.Names)
        {
            services
                .AddOptions<RuneScapeHistoryImportJobOptions>(gameName)
                .Bind(configuration.GetSection($"{RuneScapeHistoryImportJobOptions.SectionName}:{gameName}"))
                .ValidateDataAnnotations()
                .ValidateOnStart();
        }

        services.TryAddSingleton(TimeProvider.System);
        services.AddSourceHistoryWriter(configuration);
        services.TryAddScoped<RuneScapeHistoryImportStore>();
        services.AddBackgroundJobSource<RuneScapeJobSource<RuneScapeHistoryImportJob>>();
        return services;
    }
}
