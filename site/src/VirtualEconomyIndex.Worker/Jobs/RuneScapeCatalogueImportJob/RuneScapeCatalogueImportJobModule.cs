using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using VirtualEconomyIndex.Data.Composition;

namespace VirtualEconomyIndex.Worker.Jobs.RuneScapeCatalogueImportJob;

/// <summary>Registers <see cref="RuneScapeCatalogueImportJob"/>; found by assembly scanning.</summary>
public sealed class RuneScapeCatalogueImportJobModule : IFeatureModule
{
    public void Register(IServiceCollection services, IConfiguration configuration, IHostEnvironment environment)
    {
        services.AddRuneScapeCatalogueImportJob(configuration);
    }
}
