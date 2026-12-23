using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using VirtualEconomyIndex.Data.Composition;

namespace VirtualEconomyIndex.Worker.Jobs.HistoryBackcastJob;

/// <summary>Registers <see cref="HistoryBackcastJob"/>; found by assembly scanning.</summary>
public sealed class HistoryBackcastJobModule : IFeatureModule
{
    public void Register(IServiceCollection services, IConfiguration configuration, IHostEnvironment environment)
    {
        services.AddHistoryBackcastJob(configuration);
    }
}
