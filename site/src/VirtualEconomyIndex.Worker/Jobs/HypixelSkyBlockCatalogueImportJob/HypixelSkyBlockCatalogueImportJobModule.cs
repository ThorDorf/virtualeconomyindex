using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using VirtualEconomyIndex.Data.Composition;

namespace VirtualEconomyIndex.Worker.Jobs.HypixelSkyBlockCatalogueImportJob;

/// <summary>Registers <see cref="HypixelSkyBlockCatalogueImportJob"/>; found by assembly scanning.</summary>
public sealed class HypixelSkyBlockCatalogueImportJobModule : IFeatureModule
{
    public void Register(IServiceCollection services, IConfiguration configuration, IHostEnvironment environment)
    {
        services.AddHypixelSkyBlockCatalogueImportJob(configuration);
    }
}
