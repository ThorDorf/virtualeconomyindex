using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using VirtualEconomyIndex.Data.Composition;

namespace VirtualEconomyIndex.Worker.Jobs.MoversJob;

/// <summary>Registers <see cref="MoversJob"/>; the host discovers it by assembly scanning (REPO-3).</summary>
public sealed class MoversJobModule : IFeatureModule
{
    public void Register(IServiceCollection services, IConfiguration configuration, IHostEnvironment environment)
    {
        services.AddMoversJob(configuration);
    }
}
