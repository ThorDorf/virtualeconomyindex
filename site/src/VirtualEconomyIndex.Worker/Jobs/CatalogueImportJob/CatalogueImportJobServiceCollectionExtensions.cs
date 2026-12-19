using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using VirtualEconomyIndex.Data.Writers;
using VirtualEconomyIndex.Ingestion.Catalogue.CounterStrike2;
using VirtualEconomyIndex.Worker.CacheInvalidation;
using VirtualEconomyIndex.Worker.Scheduling;

namespace VirtualEconomyIndex.Worker.Jobs.CatalogueImportJob;

public static class CatalogueImportJobServiceCollectionExtensions
{
    /// <summary>
    /// Registers <see cref="CatalogueImportJob"/>, its options (<c>CatalogueImport</c>), the plan provider, the snapshot
    /// cache and the steps 100 to 400. The catalogue source itself is registered by the ByMykel catalogue module.
    /// </summary>
    public static IServiceCollection AddCatalogueImportJob(this IServiceCollection services, IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);

        services
            .AddOptions<CatalogueImportJobOptions>()
            .Bind(configuration.GetSection(CatalogueImportJobOptions.SectionName))
            .ValidateDataAnnotations()
            .ValidateOnStart();
        services
            .AddOptions<ByMykelCatalogueOptions>()
            .Bind(configuration.GetSection(ByMykelCatalogueOptions.SectionName));

        services.TryAddSingleton(TimeProvider.System);
        services.TryAddSingleton<CatalogueSnapshotCache>();
        services.TryAddScoped<CatalogueImportPlanProvider>();
        services.AddSlugAllocator();
        services.AddCacheInvalidationEventWriter();

        services.AddCatalogueImportStep<RarityImportStep>();
        services.AddCatalogueImportStep<CategoryImportStep>();
        services.AddCatalogueImportStep<ItemImportStep>();
        services.AddCatalogueImportStep<VariantImportStep>();
        services.AddBackgroundJob<CatalogueImportJob>();
        return services;
    }

    /// <summary>Registers one step of <see cref="CatalogueImportJob"/> (scoped). A second registration of the same type is ignored.</summary>
    public static IServiceCollection AddCatalogueImportStep<TStep>(this IServiceCollection services)
        where TStep : class, ICatalogueImportStep
    {
        ArgumentNullException.ThrowIfNull(services);

        services.TryAddEnumerable(ServiceDescriptor.Scoped<ICatalogueImportStep, TStep>());
        return services;
    }
}
