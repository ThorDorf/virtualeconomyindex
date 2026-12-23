using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using VirtualEconomyIndex.Data.Writers;
using VirtualEconomyIndex.Worker.CacheInvalidation;
using VirtualEconomyIndex.Worker.Jobs.RuneScape;
using VirtualEconomyIndex.Worker.Scheduling;

namespace VirtualEconomyIndex.Worker.Jobs.RuneScapeCatalogueImportJob;

public static class RuneScapeCatalogueImportJobServiceCollectionExtensions
{
    /// <summary>Registers one <see cref="RuneScapeCatalogueImportJob"/> per game and their options. The item client registers itself with the connector.</summary>
    public static IServiceCollection AddRuneScapeCatalogueImportJob(this IServiceCollection services, IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);

        foreach (var gameName in RuneScapeGames.Names)
        {
            services
                .AddOptions<RuneScapeCatalogueImportJobOptions>(gameName)
                .Bind(configuration.GetSection($"{RuneScapeCatalogueImportJobOptions.SectionName}:{gameName}"))
                .ValidateDataAnnotations()
                .ValidateOnStart();
        }

        services.TryAddSingleton(TimeProvider.System);
        services.AddSlugAllocator();
        services.AddCacheInvalidationEventWriter();
        services.AddBackgroundJobSource<RuneScapeJobSource<RuneScapeCatalogueImportJob>>();
        return services;
    }
}
