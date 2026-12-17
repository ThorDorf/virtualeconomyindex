using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using VirtualEconomyIndex.Data.Composition;

namespace VirtualEconomyIndex.Worker.Scheduling.Hosting;

/// <summary>Registers the job runner, always; <c>/jobs/run</c> is mapped by <see cref="JobRunEndpointModule"/>.</summary>
public sealed class SchedulingModule : IFeatureModule
{
    public void Register(IServiceCollection services, IConfiguration configuration, IHostEnvironment environment)
    {
        services.AddScheduling(configuration);
    }
}
