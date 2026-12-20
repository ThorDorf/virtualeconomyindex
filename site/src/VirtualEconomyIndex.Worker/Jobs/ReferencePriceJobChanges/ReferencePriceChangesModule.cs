using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using VirtualEconomyIndex.Data.Composition;

namespace VirtualEconomyIndex.Worker.Jobs.ReferencePriceJobChanges;

/// <summary>Registers <see cref="ReferencePriceChangeStep"/>; the host discovers it by assembly scanning (REPO-3).</summary>
public sealed class ReferencePriceChangesModule : IFeatureModule
{
    public void Register(IServiceCollection services, IConfiguration configuration, IHostEnvironment environment)
    {
        services.AddReferencePriceChanges(configuration);
    }
}
