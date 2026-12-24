using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using VirtualEconomyIndex.Data.Composition;

namespace VirtualEconomyIndex.Worker.Jobs.PathOfExileHistoryImportJob;

/// <summary>Registers <see cref="PathOfExileHistoryImportJob"/> and <see cref="PathOfExile2HistoryImportJob"/>; found by assembly scanning.</summary>
public sealed class PathOfExileHistoryImportJobModule : IFeatureModule
{
    public void Register(IServiceCollection services, IConfiguration configuration, IHostEnvironment environment)
    {
        services.AddPathOfExileHistoryImportJob(configuration);
        services.AddPathOfExile2HistoryImportJob(configuration);
    }
}
