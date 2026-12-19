using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using VirtualEconomyIndex.Data.Writers;
using VirtualEconomyIndex.Worker.Jobs.CatalogueImportJob;

namespace VirtualEconomyIndex.Worker.Jobs.CatalogueImportJobContainers;

public static class CatalogueContainerImportServiceCollectionExtensions
{
    /// <summary>
    /// Registers steps 500 (<see cref="ContainerImportStep"/>), 600 (<see cref="CollectionImportStep"/>) and 700
    /// (<see cref="ReleaseDetectionStep"/>) of <c>CatalogueImportJob</c> and their options
    /// (<c>CatalogueImport:Containers</c>). The job itself is registered by <c>CatalogueImportJobModule</c>.
    /// </summary>
    public static IServiceCollection AddCatalogueContainerImport(this IServiceCollection services, IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);

        services
            .AddOptions<CatalogueContainerImportOptions>()
            .Bind(configuration.GetSection(CatalogueContainerImportOptions.SectionName))
            .ValidateDataAnnotations()
            .ValidateOnStart();

        services.TryAddSingleton(TimeProvider.System);
        services.AddSlugAllocator();
        services.TryAddScoped<ContainerRarityOddsProvider>();
        services.TryAddScoped<CatalogueContainerImportLog>();

        services.AddCatalogueImportStep<ContainerImportStep>();
        services.AddCatalogueImportStep<CollectionImportStep>();
        services.AddCatalogueImportStep<ReleaseDetectionStep>();
        return services;
    }
}
