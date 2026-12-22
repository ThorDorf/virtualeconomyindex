using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using VirtualEconomyIndex.Data.Composition;

namespace VirtualEconomyIndex.Worker.Jobs.PathOfExileCatalogueImportJob;

/// <summary>Registers <see cref="PathOfExileCatalogueImportJob"/>; found by assembly scanning.</summary>
public sealed class PathOfExileCatalogueImportJobModule : IFeatureModule
{
    public void Register(IServiceCollection services, IConfiguration configuration, IHostEnvironment environment)
    {
        services.AddPathOfExileCatalogueImportJob(configuration);
    }
}
