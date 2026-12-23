using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using VirtualEconomyIndex.Data.Composition;

namespace VirtualEconomyIndex.Worker.Jobs.WaxpeerCatalogueImportJob;

/// <summary>Registers <see cref="WaxpeerCatalogueImportJob"/>; found by assembly scanning.</summary>
public sealed class WaxpeerCatalogueImportJobModule : IFeatureModule
{
    public void Register(IServiceCollection services, IConfiguration configuration, IHostEnvironment environment)
    {
        services.AddWaxpeerCatalogueImportJob(configuration);
    }
}
