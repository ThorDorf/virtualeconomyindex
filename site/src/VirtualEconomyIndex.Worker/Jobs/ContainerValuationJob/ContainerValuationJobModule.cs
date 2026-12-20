using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using VirtualEconomyIndex.Data.Composition;

namespace VirtualEconomyIndex.Worker.Jobs.ContainerValuationJob;

/// <summary>Registers <see cref="ContainerValuationJob"/>; the host discovers it by assembly scanning (REPO-3).</summary>
public sealed class ContainerValuationJobModule : IFeatureModule
{
    public void Register(IServiceCollection services, IConfiguration configuration, IHostEnvironment environment)
    {
        services.AddContainerValuationJob(configuration);
    }
}
