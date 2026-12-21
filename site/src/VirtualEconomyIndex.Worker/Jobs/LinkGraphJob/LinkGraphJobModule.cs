using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using VirtualEconomyIndex.Data.Composition;

namespace VirtualEconomyIndex.Worker.Jobs.LinkGraphJob;

/// <summary>Registers <see cref="LinkGraphJob"/>; the host discovers it by assembly scanning (REPO-3).</summary>
public sealed class LinkGraphJobModule : IFeatureModule
{
    public void Register(IServiceCollection services, IConfiguration configuration, IHostEnvironment environment)
    {
        services.AddLinkGraphJob(configuration);
    }
}
