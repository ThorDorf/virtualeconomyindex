using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using VirtualEconomyIndex.Data.Writers;
using VirtualEconomyIndex.Worker.CacheInvalidation;
using VirtualEconomyIndex.Worker.Scheduling;

namespace VirtualEconomyIndex.Worker.Jobs.OldSchoolRuneScapeCatalogueImportJob;

public static class OldSchoolRuneScapeCatalogueImportJobServiceCollectionExtensions
{
    /// <summary>Registers <see cref="OldSchoolRuneScapeCatalogueImportJob"/> and its options. The item client registers itself with the connector.</summary>
    public static IServiceCollection AddOldSchoolRuneScapeCatalogueImportJob(this IServiceCollection services, IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);

        services
            .AddOptions<OldSchoolRuneScapeCatalogueImportJobOptions>()
            .Bind(configuration.GetSection(OldSchoolRuneScapeCatalogueImportJobOptions.SectionName))
            .ValidateDataAnnotations()
            .ValidateOnStart();
        services.TryAddSingleton(TimeProvider.System);
        services.AddSlugAllocator();
        services.AddCacheInvalidationEventWriter();
        services.AddBackgroundJob<OldSchoolRuneScapeCatalogueImportJob>();
        return services;
    }
}
