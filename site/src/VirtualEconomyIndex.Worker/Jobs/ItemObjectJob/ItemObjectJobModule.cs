using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using VirtualEconomyIndex.Data.Composition;

namespace VirtualEconomyIndex.Worker.Jobs.ItemObjectJob;

/// <summary>Registers <see cref="ItemObjectJob"/>; the host discovers it by assembly scanning (REPO-3).</summary>
public sealed class ItemObjectJobModule : IFeatureModule
{
    public void Register(IServiceCollection services, IConfiguration configuration, IHostEnvironment environment)
    {
        services.AddItemObjectJob(configuration);
    }
}
