using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using VirtualEconomyIndex.Data.Composition;

namespace VirtualEconomyIndex.Worker.Jobs.MagicTheGatheringCatalogueImportJob;

/// <summary>Registers <see cref="MagicTheGatheringCatalogueImportJob"/> and the command <c>select-magic-pilot-cards</c>; found by assembly scanning.</summary>
public sealed class MagicTheGatheringCatalogueImportJobModule : IFeatureModule
{
    public void Register(IServiceCollection services, IConfiguration configuration, IHostEnvironment environment)
    {
        services.AddMagicTheGatheringCatalogueImportJob(configuration);
    }
}
