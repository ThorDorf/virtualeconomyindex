using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using VirtualEconomyIndex.Data.Composition;

namespace VirtualEconomyIndex.Worker.Jobs.ReferencePriceJob;

/// <summary>Registers <see cref="ReferencePriceJob"/>; the host discovers it by assembly scanning (REPO-3).</summary>
public sealed class ReferencePriceJobModule : IFeatureModule
{
    public void Register(IServiceCollection services, IConfiguration configuration, IHostEnvironment environment)
    {
        services.AddReferencePriceJob(configuration);
    }
}
