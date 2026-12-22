using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using VirtualEconomyIndex.Data.Composition;

namespace VirtualEconomyIndex.Worker.Jobs.OldSchoolRuneScapeCatalogueImportJob;

/// <summary>Registers <see cref="OldSchoolRuneScapeCatalogueImportJob"/>; found by assembly scanning.</summary>
public sealed class OldSchoolRuneScapeCatalogueImportJobModule : IFeatureModule
{
    public void Register(IServiceCollection services, IConfiguration configuration, IHostEnvironment environment)
    {
        services.AddOldSchoolRuneScapeCatalogueImportJob(configuration);
    }
}
