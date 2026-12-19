using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using VirtualEconomyIndex.Data.Composition;

namespace VirtualEconomyIndex.Worker.Jobs.CatalogueImportJobContainers;

/// <summary>Registers the container, collection and release steps of <c>CatalogueImportJob</c>; found by assembly scanning.</summary>
public sealed class CatalogueContainerImportModule : IFeatureModule
{
    public void Register(IServiceCollection services, IConfiguration configuration, IHostEnvironment environment)
    {
        services.AddCatalogueContainerImport(configuration);
    }
}
