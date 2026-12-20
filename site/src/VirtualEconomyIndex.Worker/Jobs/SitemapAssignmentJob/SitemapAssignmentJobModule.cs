using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using VirtualEconomyIndex.Data.Composition;

namespace VirtualEconomyIndex.Worker.Jobs.SitemapAssignmentJob;

/// <summary>Registers <see cref="SitemapAssignmentJob"/>; found by assembly scanning.</summary>
public sealed class SitemapAssignmentJobModule : IFeatureModule
{
    public void Register(IServiceCollection services, IConfiguration configuration, IHostEnvironment environment)
    {
        services.AddSitemapAssignmentJob(configuration);
    }
}
