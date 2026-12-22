using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using VirtualEconomyIndex.Data.Composition;

namespace VirtualEconomyIndex.Worker.Jobs.GameReleaseJob;

/// <summary>Registers <see cref="GameReleaseJob"/>; found by assembly scanning.</summary>
public sealed class GameReleaseJobModule : IFeatureModule
{
    public void Register(IServiceCollection services, IConfiguration configuration, IHostEnvironment environment)
    {
        services.AddGameReleaseJob(configuration);
    }
}
