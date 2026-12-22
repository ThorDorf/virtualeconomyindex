using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using VirtualEconomyIndex.Data.Composition;

namespace VirtualEconomyIndex.Worker.Jobs.EveOnline;

/// <summary>Registers the EVE Online jobs; found by assembly scanning.</summary>
public sealed class EveOnlineModule : IFeatureModule
{
    public void Register(IServiceCollection services, IConfiguration configuration, IHostEnvironment environment)
    {
        services.AddEveOnlineJobs(configuration);
    }
}
