using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using VirtualEconomyIndex.Data.Writers;
using VirtualEconomyIndex.Worker.CacheInvalidation;
using VirtualEconomyIndex.Worker.Scheduling;

namespace VirtualEconomyIndex.Worker.Jobs.MagicTheGatheringCatalogueImportJob;

public static class MagicTheGatheringCatalogueImportJobServiceCollectionExtensions
{
    /// <summary>
    /// Registers <see cref="MagicTheGatheringCatalogueImportJob"/>, its options (<c>CatalogueImport:MagicTheGathering</c>), the
    /// reader of the frozen list and the host command <c>select-magic-pilot-cards</c>.
    /// </summary>
    public static IServiceCollection AddMagicTheGatheringCatalogueImportJob(this IServiceCollection services, IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);

        services
            .AddOptions<MagicTheGatheringCatalogueImportJobOptions>()
            .Bind(configuration.GetSection(MagicTheGatheringCatalogueImportJobOptions.SectionName))
            .ValidateDataAnnotations()
            .ValidateOnStart();

        services.TryAddSingleton(TimeProvider.System);
        services.TryAddScoped<PilotCardListStore>();
        services.AddSlugAllocator();
        services.AddCacheInvalidationEventWriter();
        services.AddBackgroundJob<MagicTheGatheringCatalogueImportJob>();
        return services;
    }
}
