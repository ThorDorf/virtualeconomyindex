using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using VirtualEconomyIndex.Data.Composition;

namespace VirtualEconomyIndex.Worker.Jobs.SingleSourceGameEligibility;

/// <summary>Registers <see cref="SingleSourceGameEligibilityStep"/>; the host discovers it by assembly scanning (REPO-3).</summary>
public sealed class SingleSourceGameEligibilityModule : IFeatureModule
{
    public void Register(IServiceCollection services, IConfiguration configuration, IHostEnvironment environment)
    {
        services.AddSingleSourceGameEligibility(configuration);
    }
}
