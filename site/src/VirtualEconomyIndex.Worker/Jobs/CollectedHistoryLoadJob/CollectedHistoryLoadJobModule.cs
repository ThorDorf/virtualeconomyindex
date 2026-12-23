using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using VirtualEconomyIndex.Data.Composition;

namespace VirtualEconomyIndex.Worker.Jobs.CollectedHistoryLoadJob;

/// <summary>Registers <see cref="CollectedHistoryLoadJob"/>; found by assembly scanning.</summary>
public sealed class CollectedHistoryLoadJobModule : IFeatureModule
{
    public void Register(IServiceCollection services, IConfiguration configuration, IHostEnvironment environment)
    {
        services.AddCollectedHistoryLoadJob(configuration);
    }
}
