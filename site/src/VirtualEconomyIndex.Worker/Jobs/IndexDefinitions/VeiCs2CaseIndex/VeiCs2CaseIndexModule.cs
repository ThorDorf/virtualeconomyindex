using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using VirtualEconomyIndex.Data.Composition;

namespace VirtualEconomyIndex.Worker.Jobs.IndexDefinitions.VeiCs2CaseIndex;

/// <summary>Registers the VEI CS2 Case Index selection rule; the host discovers it by assembly scanning (REPO-3).</summary>
public sealed class VeiCs2CaseIndexModule : IFeatureModule
{
    public void Register(IServiceCollection services, IConfiguration configuration, IHostEnvironment environment)
    {
        services.AddVeiCs2CaseIndex(configuration);
    }
}
