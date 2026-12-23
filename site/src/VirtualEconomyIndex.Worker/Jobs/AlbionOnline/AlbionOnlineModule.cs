using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using VirtualEconomyIndex.Data.Composition;

namespace VirtualEconomyIndex.Worker.Jobs.AlbionOnline;

/// <summary>Registers the Albion Online jobs; found by assembly scanning.</summary>
public sealed class AlbionOnlineModule : IFeatureModule
{
    public void Register(IServiceCollection services, IConfiguration configuration, IHostEnvironment environment)
    {
        services.AddAlbionOnlineJobs(configuration);
    }
}
