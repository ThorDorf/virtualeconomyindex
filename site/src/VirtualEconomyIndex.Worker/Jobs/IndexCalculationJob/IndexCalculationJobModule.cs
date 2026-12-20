using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using VirtualEconomyIndex.Data.Composition;

namespace VirtualEconomyIndex.Worker.Jobs.IndexCalculationJob;

/// <summary>Registers <see cref="IndexCalculationJob"/>; the host discovers it by assembly scanning (REPO-3).</summary>
public sealed class IndexCalculationJobModule : IFeatureModule
{
    public void Register(IServiceCollection services, IConfiguration configuration, IHostEnvironment environment)
    {
        services.AddIndexCalculationJob(configuration);
    }
}
