using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using VirtualEconomyIndex.Data.Composition;

namespace VirtualEconomyIndex.Worker.Jobs.FinalFantasy14;

/// <summary>Registers the Final Fantasy XIV jobs; found by assembly scanning.</summary>
public sealed class FinalFantasy14Module : IFeatureModule
{
    public void Register(IServiceCollection services, IConfiguration configuration, IHostEnvironment environment)
    {
        services.AddFinalFantasy14Jobs(configuration);
    }
}
