using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using VirtualEconomyIndex.Data.Composition;

namespace VirtualEconomyIndex.Worker.Jobs.SourceHistoryImportJob;

/// <summary>Registers <see cref="SourceHistoryImportJob"/>; found by assembly scanning.</summary>
public sealed class SourceHistoryImportJobModule : IFeatureModule
{
    public void Register(IServiceCollection services, IConfiguration configuration, IHostEnvironment environment)
    {
        services.AddSourceHistoryImportJob(configuration);
    }
}
