using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using VirtualEconomyIndex.Data.Composition;

namespace VirtualEconomyIndex.Worker.Jobs.CatalogueImportJob;

/// <summary>Registers <see cref="CatalogueImportJob"/>; found by assembly scanning.</summary>
public sealed class CatalogueImportJobModule : IFeatureModule
{
    public void Register(IServiceCollection services, IConfiguration configuration, IHostEnvironment environment)
    {
        services.AddCatalogueImportJob(configuration);
    }
}
