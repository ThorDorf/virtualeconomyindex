using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using VirtualEconomyIndex.Data.Composition;

namespace VirtualEconomyIndex.Worker.Jobs.IndexBackcastJob;

/// <summary>Registers <see cref="IndexBackcastJob"/>; found by assembly scanning.</summary>
public sealed class IndexBackcastJobModule : IFeatureModule
{
    public void Register(IServiceCollection services, IConfiguration configuration, IHostEnvironment environment)
    {
        services.AddIndexBackcastJob(configuration);
    }
}
